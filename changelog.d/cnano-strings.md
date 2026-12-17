## client/cnano

- Fix a heap overflow when a call decodes into a string, bytes or collection from an earlier call (#1526)
- Empty the variable on a null result, freeing the string, bytes or collection it holds (#1526)
- Set the `size` of returned bytes to the length of the value, or to 0 when the value fails to
  decode (#1526)
- **Breaking:** Add a `capacity` field to `krpc_bytes_t`, the size of the caller's buffer, which
  `KRPC_BYTES` and `KRPC_BYTES_FROM_BUFFER` set. Bytes built over a buffer of yours without it are
  freed as heap memory (#1526)
- **Breaking:** Pass and return strings as `krpc_string_t`, which carries its length and can hold a
  result in a buffer of the caller's (#1526)
  - Wrap a literal argument in `KRPC_STR`, and a `char *` in `krpc_string_from_cstr`
  - Initialize a result to `KRPC_STRING_NULL`, or declare a buffer with `KRPC_STRING`
  - Read a result from its `data` field, and free it with `KRPC_FREE_STRING`
