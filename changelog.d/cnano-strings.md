## client/cnano

- Fix a heap overflow when a call decodes into a string, bytes or collection from an earlier call (#1526)
- Empty the variable on a null result, freeing the string, bytes or collection it holds (#1526)
- Set the `size` of returned bytes to the length of the value, or to 0 when the value fails to
  decode (#1526)
- **Breaking:** Add `capacity` and `owned` fields to `krpc_bytes_t`. Bytes go into a buffer of
  yours from `KRPC_BYTES` or `KRPC_BYTES_FROM_BUFFER`, and the library frees only data it
  allocated (#1526)
- **Breaking:** Pass and return strings as `krpc_string_t`, which carries its length and can hold a
  result in a buffer of the caller's (#1526)
  - Wrap a literal argument in `KRPC_STR`, and a `char *` in `krpc_string_from_cstr`
  - Initialize a result to `KRPC_STRING_NULL`, or declare a buffer with `KRPC_STRING`
  - Read a result from its `data` field, and free it with `KRPC_FREE_STRING`
