## client/cpp

- Connections
  - **Breaking:** Take the `connect` timeouts as `std::optional`, with `std::nullopt` for no
    timeout. A zero timeout throws `std::invalid_argument` (#1525)
  - **Breaking:** Wait indefinitely by default in `Connection::wait_for_stream_update`, and throw
    `std::invalid_argument` for a negative or NaN timeout (#1525)

## client/csharp

- Connections
  - **Breaking:** Take the connect timeout as a `TimeSpan?`, with null or
    `Timeout.InfiniteTimeSpan` for no timeout. A zero timeout throws
    `ArgumentOutOfRangeException` (#1525)

## client/java

- Connections
  - **Breaking:** Take `null` for no timeout in `Connection.newInstance` and
    `newLocalInstance`. A zero timeout throws `IllegalArgumentException` (#1525)

## client/python

- Connections
  - Raise `ValueError` for a connect timeout that is not positive (#1525)
  - Raise `ValueError` from `wait_for_stream_update` for a negative or NaN timeout (#1525)
