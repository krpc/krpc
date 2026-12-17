#pragma once

#include <krpc_cnano/krpc.pb.h>
#include <string.h>

#ifdef __cplusplus
extern "C" {
#endif

typedef struct krpc_bytes_s krpc_bytes_t;
struct krpc_bytes_s {
  size_t size;
  uint8_t* data;
  // The size of the block at data, or 0 for none
  size_t capacity;
  // Whether data is a heap block the library allocated, and frees
  bool owned;
};

#define KRPC_BYTES(name, size)        \
  uint8_t krpc_buffer_##name[(size)]; \
  krpc_bytes_t name = {(size), (krpc_buffer_##name), (size), false}
#define KRPC_BYTES_FROM_BUFFER(buffer, size) {(size), (buffer), (size), false}
#define KRPC_BYTES_NULL {0, NULL, 0, false}
// Empties bytes, and frees their data when the library allocated it
void krpc_free_bytes(krpc_bytes_t* value);

typedef struct krpc_string_s krpc_string_t;
struct krpc_string_s {
  // The length of the value, not counting the terminator after it
  size_t size;
  char* data;
  // The size of the block at data, terminator included, or 0 for none
  size_t capacity;
  // Whether data is a heap block the library allocated, and frees
  bool owned;
};

#define KRPC_STRING(name, length)              \
  char krpc_buffer_##name[(length) + 1] = {0}; \
  krpc_string_t name = {0, (krpc_buffer_##name), (length) + 1, false}
#define KRPC_STRING_FROM_BUFFER(buffer, size) {0, (buffer), (size), false}
#define KRPC_STRING_NULL {0, NULL, 0, false}
// Concatenating the argument with empty literals accepts a string literal only, as sizeof gives
// the length of nothing else
#ifdef __cplusplus
#define KRPC_STR(literal) \
  (krpc_string_t{sizeof("" literal "") - 1, const_cast<char*>("" literal ""), 0, false})
#else
#define KRPC_STR(literal) \
  ((krpc_string_t){sizeof("" literal "") - 1, (char*)("" literal ""), 0, false})
#endif
// Empties a string, and frees its data when the library allocated it
void krpc_free_string(krpc_string_t* value);

static inline krpc_string_t krpc_string_from_cstr(const char* value) {
  // A null pointer gives a size with no data, which the encoder rejects
  krpc_string_t result = {value ? strlen(value) : 1, (char*)value, 0, false};
  return result;
}

typedef uint64_t krpc_object_t;
#define KRPC_NULL ((uint64_t)0)

typedef int krpc_enum_t;

#define KRPC_NULL_LIST {0, NULL, 0, false}
#define KRPC_LIST_FROM_BUFFER(items, count) {0, (items), (count), false}

#define KRPC_NULL_SET {0, NULL, 0, false}
#define KRPC_SET_FROM_BUFFER(items, count) {0, (items), (count), false}

#define KRPC_NULL_DICTIONARY {0, NULL, 0, false}
#define KRPC_DICTIONARY_FROM_BUFFER(entries, count) {0, (entries), (count), false}

#ifdef __cplusplus
}  // extern "C"
#endif
