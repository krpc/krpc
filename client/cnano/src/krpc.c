#include <krpc_cnano.h>
#include <krpc_cnano/decoder.h>
#include <krpc_cnano/encoder.h>
#include <krpc_cnano/pb.h>
#include <krpc_cnano/pb_decode.h>
#include <krpc_cnano/pb_encode.h>
#include <stdbool.h>
#include <stddef.h>
#include <stdint.h>
#include <string.h>

/* A message is written to the connection through a buffer, rather than in the pieces the
   protocol buffer encoder works in. A piece is a field tag, a length or a single value, so a
   call handed straight to the connection costs tens of writes, each of which is a system call
   and - with the transport asked not to hold data back - a packet of its own.

   The buffer bounds how much is written at a time, never the size of a message: one larger
   than the buffer is written in as many passes as it takes. It is lent by the caller rather
   than held here, so that sending a message costs one buffer whichever way it is written. */
typedef struct {
  krpc_connection_t connection;
  uint8_t *data;
  size_t size;
  size_t used;
  bool wrote;
} krpc_writer_t;

/* The most room the size a message is prefixed with can need in front of it */
#define KRPC_SIZE_PREFIX_MAX 5

#define KRPC_PROTOCOL_VERSION 3

/* Session state is held in file statics, as a connection handle carries no state of its own.
   krpc_connect resets it, so the client supports one open connection at a time. */

/* The id of the next request, which starts at 1 in each session */
static uint64_t krpc_next_id = 1;

/* Whether the session has ended, after which a call fails without touching the connection */
static bool krpc_session_ended = false;

/* Whether no response has been read since the handshake. Until one has, a connection response
   on a resumable link answers a connection request that queued while the server was not
   reading. */
static bool krpc_awaiting_first_response = true;

/* Whether the client has closed the connection, which leaves krpc_disconnect nothing to close */
static bool krpc_closed = false;

/* Where a message is encoded before it is sent, for the common case of one that fits. Written
   to through a callback of its own rather than by pb_ostream_from_buffer, so that a message too
   big for the buffer is told apart from one that failed to encode: only the first is worth
   encoding a second time to write it a bufferful at a time. */
typedef struct {
  uint8_t *data;
  size_t size;
  size_t used;
  bool overflowed;
} krpc_buffer_t;

/* The same for reading, with one difference: the connection is only ever asked for bytes the
   message being read still has to come, so a read never waits on a message that has not been
   asked for. That is what remaining counts. */
typedef struct {
  krpc_connection_t connection;
  size_t remaining;
  size_t position;
  size_t available;
  uint8_t buffer[KRPC_BUFFER_SIZE];
} krpc_reader_t;

static bool buffer_write_callback(pb_ostream_t *stream, const uint8_t *buf, size_t count);
static bool write_callback(pb_ostream_t *stream, const uint8_t *buf, size_t count);
static bool read_callback(pb_istream_t *stream, uint8_t *buf, size_t count);
static krpc_error_t krpc_send_message(krpc_connection_t connection, const pb_msgdesc_t *fields,
                                      const void *message);

static krpc_error_t krpc_receive_message(krpc_connection_t connection, const pb_msgdesc_t *fields,
                                         void *message);

/* Send a Message holding a disconnect with the given reason */
static krpc_error_t krpc_send_disconnect(krpc_connection_t connection,
                                         krpc_schema_Disconnect_Reason reason) {
  krpc_schema_Message message = krpc_schema_Message_init_default;
  krpc_schema_Disconnect disconnect = krpc_schema_Disconnect_init_default;
  disconnect.reason = reason;
  message.which_content = krpc_schema_Message_disconnect_tag;
  message.content.disconnect = disconnect;
  return krpc_send_message(connection, krpc_schema_Message_fields, &message);
}

/* Fail with the connection error for a transport's error, which ends the session */
static krpc_error_t krpc_connection_failed(krpc_error_t cause) {
  krpc_session_ended = true;
  (void)cause;
  KRPC_FAIL_CAUSE(CONNECTION, "Connection failed", cause);
}

/* End the session on a message the server should not have sent */
static krpc_error_t krpc_protocol_error(krpc_connection_t connection) {
  krpc_send_disconnect(connection, krpc_schema_Disconnect_Reason_PROTOCOL_ERROR);
  krpc_session_ended = true;
  krpc_clear_error_cause();
  KRPC_FAIL(CONNECTION, "Unexpected message from the server");
}

/* End the session on a message that fails to parse */
static krpc_error_t krpc_malformed_message(krpc_connection_t connection) {
  krpc_send_disconnect(connection, krpc_schema_Disconnect_Reason_MALFORMED_MESSAGE);
  krpc_session_ended = true;
  krpc_clear_error_cause();
  KRPC_FAIL(CONNECTION, "Malformed message from the server");
}

/* End a handshake that failed. No session started, so krpc_disconnect has none to end. A
   resumable link stays open for the program to retry, unless the server refused the
   connection. */
static krpc_error_t krpc_handshake_failed(krpc_connection_t connection, krpc_error_t error) {
  krpc_session_ended = true;
  if (!connection.transport->resumable || error == KRPC_ERROR_CONNECTION_REFUSED) {
    krpc_close(connection);
    krpc_closed = true;
  }
  return error;
}

#ifdef KRPC_ERROR_MESSAGES

/* Add what is left of a string field to the message, in chunks, to avoid needing a buffer as
   large as the field */
static bool krpc_append_error_field(pb_istream_t *stream) {
  char chunk[32];
  while (stream->bytes_left > 0) {
    size_t size = stream->bytes_left < sizeof(chunk) ? stream->bytes_left : sizeof(chunk);
    if (!pb_read(stream, (pb_byte_t *)chunk, size))
      KRPC_CALLBACK_RETURN_STREAM_ERROR("failed to decode an error message", stream);
    krpc_append_error_message(chunk, size);
  }
  return true;
}

/* Decode the message of a connection response or a disconnect, as the cause of the error it
   fails with */
static bool krpc_decode_callback_cause(pb_istream_t *stream, const pb_field_t *field, void **arg) {
  (void)field;
  (void)arg;
  krpc_begin_error_cause();
  return krpc_append_error_field(stream);
}

/* Whether the colon after the name of a server error's exception has been added */
static bool krpc_error_described;

/* Add the colon that follows the name of an exception, once */
static void krpc_describe_error(void) {
  if (!krpc_error_described && krpc_get_error_message()[0] != '\0')
    krpc_append_error_message(": ", 2);
  krpc_error_described = true;
}

/* Decode one of the string fields of a server error onto the end of the message, after the
   separator that comes before it. A separator is skipped when nothing has been added yet, so
   that the fields the server left empty leave no stray punctuation behind. */
static bool krpc_decode_callback_error_string(pb_istream_t *stream, const pb_field_t *field,
                                              void **arg) {
  (void)arg;
  if (stream->bytes_left == 0) return true;
  if (field->tag == krpc_schema_Error_exception_tag) {
    if (krpc_get_error_message()[0] != '\0') krpc_append_error_message(".", 1);
  } else if (field->tag == krpc_schema_Error_description_tag) {
    krpc_describe_error();
  } else if (field->tag == krpc_schema_Error_stack_trace_tag) {
    krpc_describe_error();
    krpc_append_error_message("\nServer stack trace:\n", 21);
  }
  return krpc_append_error_field(stream);
}

#endif

/* The server error a response holds */
typedef struct {
  bool failed;
  uint32_t service;
  uint32_t exception;
} krpc_server_error_t;

static bool krpc_decode_callback_error(pb_istream_t *stream, const pb_field_t *field, void **arg) {
  krpc_server_error_t *server_error = (krpc_server_error_t *)(*arg);
  (void)field;
  server_error->failed = true;
#ifdef KRPC_ERROR_CODES_ONLY
  // Only the code is kept, so the error is skipped unparsed
  if (!pb_read(stream, NULL, stream->bytes_left))
    KRPC_CALLBACK_RETURN_STREAM_ERROR("failed to skip an error", stream);
#else
  {
    krpc_schema_Error error = krpc_schema_Error_init_default;
#ifdef KRPC_ERROR_MESSAGES
    krpc_begin_error_cause();
    krpc_error_described = false;
    error.service.funcs.decode = &krpc_decode_callback_error_string;
    error.exception.funcs.decode = &krpc_decode_callback_error_string;
    error.description.funcs.decode = &krpc_decode_callback_error_string;
    error.stack_trace.funcs.decode = &krpc_decode_callback_error_string;
#endif
    if (!pb_decode(stream, krpc_schema_Error_fields, &error))
      KRPC_CALLBACK_RETURN_STREAM_ERROR("failed to decode an error", stream);
#ifdef KRPC_ERROR_MESSAGES
    // An exception with an empty description keeps the colon after its name
    krpc_describe_error();
#endif
    server_error->service = error.service_id;
    server_error->exception = error.exception_id;
  }
#endif
  return true;
}

/* What the content callback of a message needs: the result to copy in, which carries the decode
   callback for its value, and the server error the decode callbacks for an error report to.
   Both are null in the handshake. */
typedef struct {
  const krpc_schema_ProcedureResult *result;
  krpc_server_error_t *server_error;
} krpc_message_decoding_t;

/* Set up the decode callbacks of a message once nanopb has started decoding it. Decoding the
   tag of a case of a Message clears the case's fields, which would discard callbacks set any
   earlier. */
static bool krpc_decode_callback_content(pb_istream_t *stream, const pb_field_t *field,
                                         void **arg) {
  const krpc_message_decoding_t *decoding = (const krpc_message_decoding_t *)(*arg);
  (void)stream;
  if (field->tag == krpc_schema_Message_response_tag && decoding->result != NULL) {
    krpc_schema_Response *response = (krpc_schema_Response *)field->pData;
    response->results[0] = *decoding->result;
    response->error.funcs.decode = &krpc_decode_callback_error;
    response->error.arg = decoding->server_error;
    response->results[0].error.funcs.decode = &krpc_decode_callback_error;
    response->results[0].error.arg = decoding->server_error;
  }
#ifdef KRPC_ERROR_MESSAGES
  if (field->tag == krpc_schema_Message_connection_response_tag)
    ((krpc_schema_ConnectionResponse *)field->pData)->message.funcs.decode =
        &krpc_decode_callback_cause;
  if (field->tag == krpc_schema_Message_disconnect_tag)
    ((krpc_schema_Disconnect *)field->pData)->message.funcs.decode = &krpc_decode_callback_cause;
#endif
  return true;
}

/* Fail on a disconnect from the server, with its reason */
static krpc_error_t krpc_disconnected(const krpc_schema_Disconnect *disconnect) {
  krpc_error_t error =
      KRPC_FAILED(KRPC_ERROR_CONNECTION, "Connection ended by the server", KRPC_NO_CAUSE);
  KRPC_SET_ERROR_DETAIL(reason, (int16_t)disconnect->reason);
  return error;
}

/* Fail on a connection response with a status other than OK. DENIED and
   WRONG_PROTOCOL_VERSION refuse the connection. On a resumable link, any other status means the
   server read part of an earlier session's message, or nothing, as the request. */
static krpc_error_t krpc_refused(const krpc_schema_ConnectionResponse *response) {
  krpc_error_t error;
  if (response->status == krpc_schema_ConnectionResponse_Status_DENIED ||
      response->status == krpc_schema_ConnectionResponse_Status_WRONG_PROTOCOL_VERSION)
    error = KRPC_FAILED(KRPC_ERROR_CONNECTION_REFUSED, "Connection refused by the server",
                        KRPC_NO_CAUSE);
  else
    error =
        KRPC_FAILED(KRPC_ERROR_CONNECTION, "Connection not accepted by the server", KRPC_NO_CAUSE);
  KRPC_SET_ERROR_DETAIL(status, (int16_t)response->status);
  return error;
}

krpc_error_t krpc_connect(krpc_connection_t connection, const char *client_name) {
  bool resumable;
  krpc_clear_error_cause();
  if (connection.transport == NULL) KRPC_FAIL(CONNECTION, "The connection is not open");
  resumable = connection.transport->resumable;
  krpc_next_id = 1;
  krpc_session_ended = false;
  krpc_awaiting_first_response = true;
  krpc_closed = false;
  {
    // Send connection request message
    krpc_schema_Message message = krpc_schema_Message_init_default;
    krpc_schema_ConnectionRequest *request = &message.content.connection_request;
    krpc_error_t error;
    message.which_content = krpc_schema_Message_connection_request_tag;
    request->protocol_version = KRPC_PROTOCOL_VERSION;
    request->client_name.funcs.encode = &krpc_encode_callback_cstring;
    request->client_name.arg = (void *)(client_name != NULL ? client_name : "");
    error = krpc_send_message(connection, krpc_schema_Message_fields, &message);
    if (error != KRPC_OK) return krpc_handshake_failed(connection, error);
  }

  while (true) {
    // Receive connection response message
    krpc_schema_Message message = krpc_schema_Message_init_default;
    krpc_schema_ConnectionResponse *response = &message.content.connection_response;
    krpc_message_decoding_t decoding = {NULL, NULL};
    krpc_error_t error;
    message.cb_content.funcs.decode = &krpc_decode_callback_content;
    message.cb_content.arg = &decoding;
    error = krpc_receive_message(connection, krpc_schema_Message_fields, &message);
    if (error != KRPC_OK) {
      // On a resumable link this can be part of an earlier session's message, read as one of
      // its own
      if (error != KRPC_ERROR_CONNECTION) {
        krpc_clear_error_cause();
        error = KRPC_FAILED(KRPC_ERROR_CONNECTION, "Malformed connection response", KRPC_NO_CAUSE);
      }
      return krpc_handshake_failed(connection, error);
    }
    if (message.which_content != krpc_schema_Message_connection_response_tag) {
      // On a resumable link, a disconnect can end the session the request landed in, such as
      // part of an earlier session's message. The server then waits for a new request.
      if (message.which_content == krpc_schema_Message_disconnect_tag)
        return krpc_handshake_failed(connection, krpc_disconnected(&message.content.disconnect));
      // A message left on the line by an earlier session
      if (resumable) continue;
      krpc_clear_error_cause();
      return krpc_handshake_failed(
          connection, KRPC_FAILED(KRPC_ERROR_CONNECTION,
                                  "Expected a response to the connection request", KRPC_NO_CAUSE));
    }

    if (response->status != krpc_schema_ConnectionResponse_Status_OK)
      return krpc_handshake_failed(connection, krpc_refused(response));
    krpc_clear_error_cause();
    if (response->protocol_version != KRPC_PROTOCOL_VERSION)
      return krpc_handshake_failed(
          connection,
          KRPC_FAILED(KRPC_ERROR_CONNECTION_REFUSED,
                      "The server does not support the client's protocol version", KRPC_NO_CAUSE));
    return KRPC_OK;
  }
}

krpc_error_t krpc_disconnect(krpc_connection_t connection) {
  krpc_error_t error;
  krpc_clear_error_cause();
  if (connection.transport == NULL) KRPC_FAIL(CONNECTION, "The connection is not open");
  if (krpc_closed) return KRPC_OK;
  if (!krpc_session_ended) {
    // The connection closes whether or not the server hears of it
    KRPC_MUTE_FAILURES(true);
    krpc_send_disconnect(connection, krpc_schema_Disconnect_Reason_CLOSED);
    KRPC_MUTE_FAILURES(false);
  }
  krpc_session_ended = true;
  krpc_closed = true;
  error = krpc_close(connection);
  if (error != KRPC_OK) KRPC_FAIL_CAUSE(CONNECTION, "Failed to close the connection", error);
  return KRPC_OK;
}

static krpc_error_t krpc_send_and_receive(krpc_connection_t connection,
                                          krpc_schema_ProcedureResult *result,
                                          krpc_schema_ProcedureCall *call) {
  uint64_t id;
  krpc_clear_error_cause();
  if (krpc_session_ended) KRPC_FAIL(CONNECTION, "The connection has ended");
  id = krpc_next_id++;
  {
    // Create request message containing the procedure call
    krpc_schema_Message message = krpc_schema_Message_init_default;
    krpc_schema_Request *request = &message.content.request;
    message.which_content = krpc_schema_Message_request_tag;
    request->id = id;
    request->calls[0] = *call;
    request->calls_count = 1;
    KRPC_RETURN_ON_ERROR(krpc_send_message(connection, krpc_schema_Message_fields, &message));
  }

  while (true) {
    // Receive response message
    krpc_schema_Message message = krpc_schema_Message_init_default;
    krpc_schema_Response *response = &message.content.response;
    krpc_server_error_t server_error = {false, 0, 0};
    krpc_message_decoding_t decoding;
    decoding.result = result;
    decoding.server_error = &server_error;
    message.cb_content.funcs.decode = &krpc_decode_callback_content;
    message.cb_content.arg = &decoding;

    {
      krpc_error_t error = krpc_receive_message(connection, krpc_schema_Message_fields, &message);
      if (error == KRPC_ERROR_ENCODING) return krpc_malformed_message(connection);
      if (error != KRPC_OK) return error;
    }

    switch (message.which_content) {
      case krpc_schema_Message_response_tag:
        break;
      case krpc_schema_Message_disconnect_tag:
        krpc_session_ended = true;
        return krpc_disconnected(&message.content.disconnect);
      case krpc_schema_Message_connection_response_tag:
        // Each connection request that queued while the server was not reading starts a new
        // session, and its OK replaces the current one
        if (connection.transport->resumable && krpc_awaiting_first_response) {
          if (message.content.connection_response.status !=
              krpc_schema_ConnectionResponse_Status_OK) {
            krpc_session_ended = true;
            return krpc_refused(&message.content.connection_response);
          }
          krpc_clear_error_cause();
          continue;
        }
        return krpc_protocol_error(connection);
      case 0:
      case krpc_schema_Message_stream_update_tag:
        // A message of a kind this client does not know is skipped, as is a stream update. With
        // no streams, an update can only be a firing of an event a call returned.
        continue;
      default:
        return krpc_protocol_error(connection);
    }

    if (response->id != id) return krpc_protocol_error(connection);
    krpc_awaiting_first_response = false;

    if (server_error.failed) {
      // The message is the one decoded from the error
#ifndef KRPC_ERROR_CODES_ONLY
      krpc_fail(KRPC_ERROR_SERVER, NULL, KRPC_NO_CAUSE);
      krpc_last_error.service = server_error.service;
      krpc_last_error.exception = server_error.exception;
#elif defined(KRPC_PRINTS_ERRORS)
      krpc_fail(KRPC_ERROR_SERVER, "The server returned an error", KRPC_NO_CAUSE);
#endif
      return KRPC_ERROR_SERVER;
    }

    // A response holds one result, for its one call
    if (response->results_count != 1) return krpc_protocol_error(connection);
    *result = response->results[0];
    if (result->is_null && krpc_result_has_value(result))
      KRPC_FAIL(ENCODING, "A null result has a value");
    return KRPC_OK;
  }
}

krpc_error_t krpc_invoke(krpc_connection_t connection, krpc_schema_ProcedureResult *result,
                         krpc_schema_ProcedureCall *call) {
  krpc_error_t error = krpc_send_and_receive(connection, result, call);
  // The caller returns on a failure without freeing the value that was decoded before it
  if (error != KRPC_OK && krpc_result_has_value(result))
    krpc_free_result((krpc_result_t *)result->value.arg);
  return error;
}

static bool buffer_write_callback(pb_ostream_t *stream, const uint8_t *buf, size_t count) {
  krpc_buffer_t *buffer = (krpc_buffer_t *)stream->state;
  if (count > buffer->size - buffer->used) {
    buffer->overflowed = true;
    // The message is encoded again, so the failure the overflow causes is not one
    KRPC_MUTE_FAILURES(true);
    return false;
  }
  memcpy(buffer->data + buffer->used, buf, count);
  buffer->used += count;
  return true;
}

/* Hand what has been buffered to the connection */
static krpc_error_t krpc_writer_flush(krpc_writer_t *writer) {
  size_t used = writer->used;
  writer->used = 0;
  if (used == 0) return KRPC_OK;
  writer->wrote = true;
  return krpc_write(writer->connection, writer->data, used);
}

static bool write_callback(pb_ostream_t *stream, const uint8_t *buf, size_t count) {
  krpc_writer_t *writer = (krpc_writer_t *)stream->state;
  while (count > 0) {
    size_t space;
    size_t take;
    if (writer->used == writer->size) KRPC_CALLBACK_RETURN_ON_ERROR(krpc_writer_flush(writer));
    space = writer->size - writer->used;
    take = count < space ? count : space;
    memcpy(writer->data + writer->used, buf, take);
    writer->used += take;
    buf += take;
    count -= take;
  }
  return true;
}

/* Ask the connection for as much of what the message has left to come as the buffer will hold */
static krpc_error_t krpc_reader_fill(krpc_reader_t *reader) {
  size_t wanted = reader->remaining;
  if (wanted == 0) KRPC_FAIL(ENCODING, "Read past the end of the message");
  if (wanted > sizeof(reader->buffer)) wanted = sizeof(reader->buffer);
  KRPC_RETURN_ON_ERROR(krpc_read(reader->connection, reader->buffer, wanted));
  reader->position = 0;
  reader->available = wanted;
  reader->remaining -= wanted;
  return KRPC_OK;
}

static bool read_callback(pb_istream_t *stream, uint8_t *buf, size_t count) {
  krpc_reader_t *reader = (krpc_reader_t *)stream->state;
  while (count > 0) {
    size_t take;
    if (reader->position == reader->available) {
      krpc_error_t error = krpc_reader_fill(reader);
      if (error == KRPC_ERROR_EOF) stream->bytes_left = 0;
      KRPC_CALLBACK_RETURN_ON_ERROR(error);
    }
    take = reader->available - reader->position;
    if (take > count) take = count;
    memcpy(buf, reader->buffer + reader->position, take);
    reader->position += take;
    buf += take;
    count -= take;
  }
  return true;
}

/* The size a message is prefixed with, read a byte at a time as it is the only part of a
   message whose length is not known before it has been read. Knowing the size is what lets
   the rest of the message be read in whole buffers. */
static krpc_error_t krpc_read_size(krpc_connection_t connection, size_t *size) {
  uint8_t byte;
  uint32_t result = 0;
  unsigned int shift = 0;
  do {
    // A size is 32 bits, so five bytes carry the whole of it, the fifth its top four bits
    if (shift >= 35) KRPC_FAIL(ENCODING, "Message size too big");
    KRPC_RETURN_ON_ERROR(krpc_read(connection, &byte, 1));
    if (shift == 28 && (byte & 0x70)) KRPC_FAIL(ENCODING, "Message size too big");
    result |= (uint32_t)(byte & 0x7F) << shift;
    shift += 7;
  } while (byte & 0x80);
#if SIZE_MAX < UINT32_MAX
  if (result > SIZE_MAX) KRPC_FAIL(ENCODING, "Message size too big");
#endif
  *size = (size_t)result;
  return KRPC_OK;
}

/* How many bytes the size a message is prefixed with takes to write */
static size_t krpc_size_prefix_length(size_t size) {
  size_t length = 1;
  while (size >= 0x80) {
    size >>= 7;
    length++;
  }
  return length;
}

static krpc_error_t krpc_send_message(krpc_connection_t connection, const pb_msgdesc_t *fields,
                                      const void *message) {
  uint8_t data[KRPC_BUFFER_SIZE];
  krpc_buffer_t buffer;
  pb_ostream_t stream = {&buffer_write_callback, NULL, SIZE_MAX, 0};
  bool encoded;
  bool muted;
  buffer.data = data + KRPC_SIZE_PREFIX_MAX;
  buffer.size = sizeof(data) - KRPC_SIZE_PREFIX_MAX;
  buffer.used = 0;
  buffer.overflowed = false;
  stream.state = &buffer;
  krpc_callback_error = KRPC_OK;
  muted = KRPC_FAILURES_MUTED;
  /* A message is prefixed with its size, so writing one in order means knowing how long it is
     before it has been encoded, which costs a pass over it to measure. Encoding it into the
     buffer with room left in front instead means the size is known once it is there, and can
     be written into the room left for it. That halves what encoding a message costs. */
  encoded = pb_encode(&stream, fields, message);
  KRPC_MUTE_FAILURES(muted);
  if (encoded) {
    size_t size = buffer.used;
    size_t length = krpc_size_prefix_length(size);
    uint8_t *at = buffer.data - length;
    uint8_t *start = at;
    while (size >= 0x80) {
      *at++ = (uint8_t)(size | 0x80);
      size >>= 7;
    }
    *at = (uint8_t)size;
    {
      krpc_error_t error = krpc_write(connection, start, length + buffer.used);
      if (error != KRPC_OK) return krpc_connection_failed(error);
    }
    return KRPC_OK;
  }
  /* A message that failed to encode for any other reason would only fail the same way again,
     so it is reported here rather than encoded a second time. */
  if (!buffer.overflowed) KRPC_FAIL_STREAM(ENCODING, "Failed to encode a message", &stream);
  /* Larger than the buffer, so it is measured and then written a bufferful at a time, through
     the same buffer the message did not fit in. */
  {
    krpc_writer_t writer;
    pb_ostream_t streamed = {&write_callback, NULL, SIZE_MAX, 0};
    writer.connection = connection;
    writer.data = data;
    writer.size = sizeof(data);
    writer.used = 0;
    writer.wrote = false;
    streamed.state = &writer;
    krpc_callback_error = KRPC_OK;
    if (!pb_encode_delimited(&streamed, fields, message)) {
      krpc_error_t error =
          krpc_stream_failed(KRPC_ERROR_ENCODING, KRPC_ERROR_TEXT("Failed to encode a message"));
      if (error == KRPC_ERROR_IO || error == KRPC_ERROR_EOF) return krpc_connection_failed(error);
      // Part of the message has been sent, so the session cannot go on
      if (writer.wrote) krpc_session_ended = true;
      return error;
    }
    {
      krpc_error_t error = krpc_writer_flush(&writer);
      if (error != KRPC_OK) return krpc_connection_failed(error);
    }
    return KRPC_OK;
  }
}

static krpc_error_t krpc_receive_message(krpc_connection_t connection, const pb_msgdesc_t *fields,
                                         void *message) {
  krpc_reader_t reader;
  pb_istream_t stream = {&read_callback, NULL, 0};
  size_t size;
  {
    krpc_error_t error = krpc_read_size(connection, &size);
    if (error == KRPC_ERROR_IO || error == KRPC_ERROR_EOF) return krpc_connection_failed(error);
    if (error != KRPC_OK) return error;
  }
  reader.connection = connection;
  reader.remaining = size;
  reader.position = 0;
  reader.available = 0;
  stream.state = &reader;
  stream.bytes_left = size;
  krpc_callback_error = KRPC_OK;
  if (!pb_decode(&stream, fields, message)) {
    krpc_error_t error =
        krpc_stream_failed(KRPC_ERROR_ENCODING, KRPC_ERROR_TEXT("Failed to decode a message"));
    if (error == KRPC_ERROR_IO || error == KRPC_ERROR_EOF) return krpc_connection_failed(error);
    // The rest of the message is skipped, so the next read starts at the next message
    while (reader.remaining > 0) {
      krpc_error_t skipped = krpc_reader_fill(&reader);
      if (skipped != KRPC_OK) return krpc_connection_failed(skipped);
    }
    return error;
  }
  return KRPC_OK;
}
