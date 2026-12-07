## server

- Server side functions
  - Wait for each procedure that takes several ticks that a function calls, in a run, a stream
    or an event
  - Add `Expression.WaitTicks` and `Expression.WaitUntil`

## client/python

- Server side functions
  - Add `krpc.wait_ticks` and `krpc.wait_until`, for a function to wait on the server

## client/csharp

- Server side functions
  - Add `Function.WaitTicks` and `Function.WaitUntil`, for a function to wait on the server

## client/js

- Server side functions
  - Add `waitTicks` and `waitUntil`, for a function to wait on the server
