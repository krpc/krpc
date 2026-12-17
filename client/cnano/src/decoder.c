#include <krpc_cnano/decoder.h>
#include <krpc_cnano/error.h>
#include <krpc_cnano/krpc.pb.h>
#include <krpc_cnano/memory.h>
#include <krpc_cnano/pb.h>
#include <krpc_cnano/pb_decode.h>
#include <krpc_cnano/types.h>
#include <stdbool.h>
#include <stddef.h>
#include <stdint.h>
#ifdef __AVR__
#include <krpc_cnano/utils.h>
#endif

// Callback to decode a return value from a procedure result
static bool krpc_return_value_decoder(pb_istream_t *stream, const pb_field_t *field, void **arg) {
  krpc_result_t *result = (krpc_result_t *)(*arg);
  uint32_t size = stream->bytes_left;
  uint8_t *buffer;
  // An empty value needs no buffer
  if (size == 0) return true;
  buffer = (uint8_t *)krpc_malloc(sizeof(uint8_t) * size);
  if (buffer == NULL) KRPC_CALLBACK_FAIL(NO_MEMORY, "Out of memory for a result");
  if (!pb_read(stream, buffer, size)) {
    krpc_free(buffer);
    KRPC_CALLBACK_RETURN_ERROR("decoding return value");
  }
  result->size = size;
  result->buffer = buffer;
  return true;
}

krpc_error_t krpc_init_result(krpc_result_t *result) {
  result->message.value.funcs.decode = &krpc_return_value_decoder;
  result->message.value.arg = result;
  return KRPC_OK;
}

krpc_error_t krpc_free_result(krpc_result_t *result) {
  if (result->buffer) {
    krpc_free(result->buffer);
    result->buffer = NULL;
  }
  // A result used again holds no value until the next one is decoded
  result->size = 0;
  return KRPC_OK;
}

bool krpc_result_has_value(const krpc_schema_ProcedureResult *message) {
  if (message->value.funcs.decode != &krpc_return_value_decoder) return false;
  return ((const krpc_result_t *)message->value.arg)->size > 0;
}

krpc_error_t krpc_get_return_value(krpc_result_t *result, pb_istream_t *stream) {
  *stream = pb_istream_from_buffer(result->buffer, result->size);
  return KRPC_OK;
}

krpc_error_t krpc_decode_double(pb_istream_t *stream, double *value) {
#ifndef __AVR__
  if (!pb_decode_fixed64(stream, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode double", stream);
#else
  uint64_t tmp;
  if (!pb_decode_fixed64(stream, &tmp))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode double", stream);
  krpc_float64_to_float32(&tmp, value);
#endif
  return KRPC_OK;
}

/*[[[cog
types = [
  ('float',  'float',    'fixed32', None),
  ('int32',  'int32_t',  'svarint',  'int64_t'),
  ('int64',  'int64_t',  'svarint',  None),
  ('uint32', 'uint32_t', 'varint32', None),
  ('uint64', 'uint64_t', 'varint',   None),
  ('bool',   'bool',     'varint32', 'uint32_t'),
  ('enum',   'krpc_enum_t',   'svarint', 'int64_t')
]

for typ, ctyp, dec, int_fix in types:
  cog.outl('krpc_error_t krpc_decode_%s(pb_istream_t * stream, %s * value) {' % (typ, ctyp))
  value = '&tmp' if int_fix else 'value'
  if int_fix:
    cog.outl('  %s tmp;' % int_fix);
  cog.outl('  if (!pb_decode_%s(stream, %s))' % (dec, value))
  cog.outl('    KRPC_FAIL_STREAM(ENCODING, "Failed to decode %s", stream);' % typ)
  if int_fix:
    cog.outl('  *value = (%s)tmp;' % ctyp)
  cog.outl("""  return KRPC_OK;
}
""")
]]]*/
krpc_error_t krpc_decode_float(pb_istream_t *stream, float *value) {
  if (!pb_decode_fixed32(stream, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode float", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_int32(pb_istream_t *stream, int32_t *value) {
  int64_t tmp;
  if (!pb_decode_svarint(stream, &tmp))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode int32", stream);
  *value = (int32_t)tmp;
  return KRPC_OK;
}

krpc_error_t krpc_decode_int64(pb_istream_t *stream, int64_t *value) {
  if (!pb_decode_svarint(stream, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode int64", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_uint32(pb_istream_t *stream, uint32_t *value) {
  if (!pb_decode_varint32(stream, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode uint32", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_uint64(pb_istream_t *stream, uint64_t *value) {
  if (!pb_decode_varint(stream, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode uint64", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_bool(pb_istream_t *stream, bool *value) {
  uint32_t tmp;
  if (!pb_decode_varint32(stream, &tmp))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode bool", stream);
  *value = (bool)tmp;
  return KRPC_OK;
}

krpc_error_t krpc_decode_enum(pb_istream_t *stream, krpc_enum_t *value) {
  int64_t tmp;
  if (!pb_decode_svarint(stream, &tmp)) KRPC_FAIL_STREAM(ENCODING, "Failed to decode enum", stream);
  *value = (krpc_enum_t)tmp;
  return KRPC_OK;
}

// [[[end]]]

/* An object is an Object message. C has no classes, so the ids of the object's own class are
   read and not used. */
krpc_error_t krpc_decode_object(pb_istream_t *stream, krpc_object_t *value) {
  krpc_schema_Object message = krpc_schema_Object_init_zero;
  if (!pb_decode(stream, krpc_schema_Object_fields, &message))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode object", stream);
  *value = message.id;
  return KRPC_OK;
}

// Empties a value. A heap block of the library's is freed, a buffer of the caller's is kept, and
// borrowed data is let go.
static void krpc_free_buffer(pb_byte_t **data, size_t *size, size_t *capacity, bool *owned,
                             bool terminated) {
  if (*owned) {
    krpc_free(*data);
    *capacity = 0;
  }
  if (*capacity == 0)
    *data = NULL;
  else if (terminated)
    (*data)[0] = 0;
  *size = 0;
  *owned = false;
}

// Decodes a length-prefixed value into the block at data, when it fits, or else into a new heap
// block. A terminated value has a terminator after it, and the block holds one.
static krpc_error_t krpc_decode_buffer(pb_istream_t *stream, pb_byte_t **data, size_t *size,
                                       size_t *capacity, bool *owned, bool terminated) {
  // The variable is emptied first, so a value that fails to decode leaves it empty. A block of
  // the library's is kept, for a value that fits.
  if (!*owned && *capacity == 0)
    *data = NULL;
  else if (terminated && *capacity > 0)
    (*data)[0] = 0;
  *size = 0;
  uint32_t length;
  if (!pb_decode_varint32(stream, &length))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode the length of a value", stream);
  if ((size_t)length + terminated > *capacity) {
    if (!*owned && *capacity > 0) {
      krpc_error_t error = KRPC_FAILED(KRPC_ERROR_BUFFER_TOO_SMALL,
                                       "Not enough space for a value in the buffer", KRPC_NO_CAUSE);
      // The variable stays empty, and the error tells the caller the space the value needs
      KRPC_SET_ERROR_DETAIL(needed_size, length);
      return error;
    }
    // A block too small for the value is freed before the next is allocated, so that a first-fit
    // allocator can reuse its space
    krpc_free_buffer(data, size, capacity, owned, terminated);
    // A length past the end of the stream fails at the read, so it gets no block of that size
    size_t available = length <= stream->bytes_left ? length : 0;
    if (available + terminated > 0) {
      *data = (pb_byte_t *)krpc_malloc(available + terminated);
      if (!*data) KRPC_FAIL(NO_MEMORY, "Out of memory for a value");
      *capacity = available + terminated;
      *owned = true;
    }
  }
  if (!pb_read(stream, *data, length)) {
    if (terminated) (*data)[0] = 0;
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode a value", stream);
  }
  if (terminated) (*data)[length] = 0;
  *size = length;
  return KRPC_OK;
}

void krpc_free_string(krpc_string_t *value) {
  pb_byte_t *data = (pb_byte_t *)value->data;
  krpc_free_buffer(&data, &value->size, &value->capacity, &value->owned, true);
  value->data = (char *)data;
}

void krpc_free_bytes(krpc_bytes_t *value) {
  krpc_free_buffer(&value->data, &value->size, &value->capacity, &value->owned, false);
}

krpc_error_t krpc_decode_string(pb_istream_t *stream, krpc_string_t *value) {
  pb_byte_t *data = (pb_byte_t *)value->data;
  krpc_error_t error =
      krpc_decode_buffer(stream, &data, &value->size, &value->capacity, &value->owned, true);
  value->data = (char *)data;
  return error;
}

krpc_error_t krpc_decode_bytes(pb_istream_t *stream, krpc_bytes_t *value) {
  return krpc_decode_buffer(stream, &value->data, &value->size, &value->capacity, &value->owned,
                            false);
}

/*[[[cog
types = ['Tuple', 'List', 'Set', 'Dictionary', 'DictionaryEntry']
for typ in types:
  cog.outl("""
krpc_error_t krpc_decode_message_""" + typ + """(
  pb_istream_t * stream, krpc_schema_""" + typ + """ * value) {
  if (!pb_decode(stream, krpc_schema_""" + typ + """_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode """ + typ + """", stream);
  return KRPC_OK;
}""")
]]]*/

krpc_error_t krpc_decode_message_Tuple(pb_istream_t *stream, krpc_schema_Tuple *value) {
  if (!pb_decode(stream, krpc_schema_Tuple_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode Tuple", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_message_List(pb_istream_t *stream, krpc_schema_List *value) {
  if (!pb_decode(stream, krpc_schema_List_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode List", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_message_Set(pb_istream_t *stream, krpc_schema_Set *value) {
  if (!pb_decode(stream, krpc_schema_Set_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode Set", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_message_Dictionary(pb_istream_t *stream, krpc_schema_Dictionary *value) {
  if (!pb_decode(stream, krpc_schema_Dictionary_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode Dictionary", stream);
  return KRPC_OK;
}

krpc_error_t krpc_decode_message_DictionaryEntry(pb_istream_t *stream,
                                                 krpc_schema_DictionaryEntry *value) {
  if (!pb_decode(stream, krpc_schema_DictionaryEntry_fields, value))
    KRPC_FAIL_STREAM(ENCODING, "Failed to decode DictionaryEntry", stream);
  return KRPC_OK;
}
// [[[end]]]
