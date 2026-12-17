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
  // The size of the caller's buffer at data, or 0 when data is NULL or a heap block
  size_t capacity;
};

#define KRPC_BYTES(name, size)        \
  uint8_t krpc_buffer_##name[(size)]; \
  krpc_bytes_t name = {(size), (krpc_buffer_##name), (size)};
#define KRPC_BYTES_FROM_BUFFER(buffer, size) {(size), (buffer), (size)}
#define KRPC_BYTES_NULL {0, NULL, 0}
#define KRPC_FREE_BYTES(b) \
  {                        \
    if (b.capacity == 0) { \
      krpc_free(b.data);   \
      b.data = NULL;       \
    }                      \
    b.size = 0;            \
  }

typedef struct krpc_string_s krpc_string_t;
struct krpc_string_s {
  // The length of the value, not counting the terminator after it
  size_t size;
  char* data;
  // The size of the caller's buffer at data, terminator included, or 0 when data is NULL or a heap
  // block
  size_t capacity;
};

#define KRPC_STRING(name, length)              \
  char krpc_buffer_##name[(length) + 1] = {0}; \
  krpc_string_t name = {0, (krpc_buffer_##name), (length) + 1};
#define KRPC_STRING_FROM_BUFFER(buffer, size) {0, (buffer), (size)}
#define KRPC_STRING_NULL {0, NULL, 0}
// Concatenating the argument with empty literals accepts a string literal only, as sizeof gives
// the length of nothing else
#ifdef __cplusplus
#define KRPC_STR(literal) \
  (krpc_string_t{sizeof("" literal "") - 1, const_cast<char*>("" literal ""), 0})
#else
#define KRPC_STR(literal) ((krpc_string_t){sizeof("" literal "") - 1, (char*)("" literal ""), 0})
#endif
#define KRPC_FREE_STRING(s) \
  {                         \
    if (s.capacity == 0) {  \
      krpc_free(s.data);    \
      s.data = NULL;        \
    } else if (s.data) {    \
      s.data[0] = 0;        \
    }                       \
    s.size = 0;             \
  }

static inline krpc_string_t krpc_string_from_cstr(const char* value) {
  // A null pointer gives a size with no data, which the encoder rejects
  krpc_string_t result = {value ? strlen(value) : 1, (char*)value, 0};
  return result;
}

typedef uint64_t krpc_object_t;
#define KRPC_NULL ((uint64_t)0)

typedef int krpc_enum_t;

#define KRPC_NULL_LIST {0, NULL}
#define KRPC_FREE_LIST(l)      \
  {                            \
    krpc_free((void*)l.items); \
    l.items = NULL;            \
    l.size = 0;                \
  }

#define KRPC_NULL_SET {0, NULL}
#define KRPC_FREE_SET(s)       \
  {                            \
    krpc_free((void*)s.items); \
    s.items = NULL;            \
    s.size = 0;                \
  }

#define KRPC_NULL_DICTIONARY {0, NULL}
#define KRPC_FREE_DICTIONARY(d) \
  {                             \
    krpc_free(d.entries);       \
    d.entries = NULL;           \
    d.size = 0;                 \
  }

#ifdef __cplusplus
}  // extern "C"
#endif
