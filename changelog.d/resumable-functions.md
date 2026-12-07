## server

- Server side functions
  - Let a function wait for a procedure that takes several ticks, such as `WarpTo` (#1470)
  - Add `Expression.WaitTicks` and `Expression.WaitUntil` (#1470)

## experimental/ksa

- Mod
  - Let a server side function wait for a procedure that takes several ticks, such as
    `KFS.Computer.ReadGlobal` (#1470)
  - Add `Expression.WaitTicks` and `Expression.WaitUntil` to server side functions (#1470)

## client/python

- Server side functions
  - Add `krpc.wait_ticks` and `krpc.wait_until`, for a function to wait on the server (#1470)

## client/csharp

- Server side functions
  - Add `Function.WaitTicks` and `Function.WaitUntil`, for a function to wait on the server (#1470)

## client/js

- Server side functions
  - Add `waitTicks` and `waitUntil`, for a function to wait on the server (#1470)
