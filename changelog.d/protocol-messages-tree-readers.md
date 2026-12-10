## server

- **Breaking:** Group the members of each service in the `Services` message into procedures,
  properties and the members of each class, and give a class's base as a `Type` (#1489)
- **Breaking:** Return the service definitions from `KRPC.GetServices` as the bytes of a
  `Services` message, and a stream id from `KRPC.AddStream` and `KRPC.AddFunctionStream` as a
  `uint64` (#1489)
- **Breaking:** Remove the `STREAM` and `SERVICES` type codes (#1489)
- Writing services
  - **Breaking:** Reject a procedure or structure field that takes or returns a type from
    `KRPC.Service.Messages` (#1489)

## experimental/ksa

- **Breaking:** Group the members of each service in the `Services` message into procedures,
  properties and the members of each class, and give a class's base as a `Type` (#1489)
- **Breaking:** Return the service definitions from `KRPC.GetServices` as the bytes of a
  `Services` message, and a stream id from `KRPC.AddStream` and `KRPC.AddFunctionStream` as a
  `uint64` (#1489)
- **Breaking:** Remove the `STREAM` and `SERVICES` type codes (#1489)
- Mod
  - **Breaking:** Reject a procedure or structure field that takes or returns a type from
    `KRPC.Service.Messages` (#1489)

## client/js

- Raise `ConnectionError` when the service definitions do not parse (#1489)
