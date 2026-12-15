#pragma once

#include <krpc_cnano.h>
#include <krpc_cnano/encoder.h>
#include <krpc_cnano/pb_encode.h>

#include <cstdint>
#include <deque>
#include <string>
#include <vector>

#include "gtest/gtest.h"

// A transport over memory, with the bytes to read queued up front
struct memory_link {
  std::deque<uint8_t> incoming;
  std::vector<uint8_t> outgoing;
  // The message of the failure each write returns, or empty for a write to succeed
  std::string write_failure;
  int closes = 0;

  // Queue a message from the server, prefixed with its size. Message_init_default initializes
  // only the first case of the content union, so each message sets its own case to its default
  void queue(const krpc_schema_Message& message) {
    std::vector<uint8_t> data(1024);
    pb_ostream_t stream = pb_ostream_from_buffer(data.data(), data.size());
    ASSERT_TRUE(pb_encode_delimited(&stream, krpc_schema_Message_fields, &message));
    incoming.insert(incoming.end(), data.begin(), data.begin() + stream.bytes_written);
  }

  void queue_connection_response(
      krpc_schema_ConnectionResponse_Status status = krpc_schema_ConnectionResponse_Status_OK,
      const char* message = "") {
    krpc_schema_Message response = krpc_schema_Message_init_default;
    response.which_content = krpc_schema_Message_connection_response_tag;
    response.content.connection_response = krpc_schema_ConnectionResponse_init_default;
    response.content.connection_response.status = status;
    response.content.connection_response.protocol_version = 3;
    response.content.connection_response.message.funcs.encode = &krpc_encode_callback_cstring;
    response.content.connection_response.message.arg = const_cast<char*>(message);
    queue(response);
  }
};

inline krpc_error_t memory_read(uintptr_t handle, uint8_t* buf, size_t count) {
  auto* link = reinterpret_cast<memory_link*>(handle);
  for (size_t i = 0; i < count; i++) {
    if (link->incoming.empty()) return KRPC_ERROR_EOF;
    buf[i] = link->incoming.front();
    link->incoming.pop_front();
  }
  return KRPC_OK;
}

inline krpc_error_t memory_write(uintptr_t handle, const uint8_t* buf, size_t count) {
  auto* link = reinterpret_cast<memory_link*>(handle);
  if (!link->write_failure.empty()) {
    krpc_set_error_cause(link->write_failure.c_str());
    return KRPC_ERROR_IO;
  }
  link->outgoing.insert(link->outgoing.end(), buf, buf + count);
  return KRPC_OK;
}

inline krpc_error_t memory_close(uintptr_t handle) {
  reinterpret_cast<memory_link*>(handle)->closes++;
  return KRPC_OK;
}

const krpc_transport_t memory_transport = {&memory_read, &memory_write, &memory_close, false};

inline krpc_connection_t memory_connection(memory_link* link,
                                           const krpc_transport_t* transport = &memory_transport) {
  krpc_connection_t connection;
  connection.transport = transport;
  connection.handle = reinterpret_cast<uintptr_t>(link);
  return connection;
}
