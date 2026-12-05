## client/cpp

- Streams and events
  - **Breaking:** Replace the `_stream` function of each member with `stream()` on the
    `krpc::Call<T>` its `_call` function returns (#1464)
