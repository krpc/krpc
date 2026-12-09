## server

- **Breaking:** Add `KRPC.Services`, which returns the service definitions as structures, and make
  `KRPC.GetServices` internal (#1488)
- Add `Event`, `ProcedureCall`, `Stream` and `Services` to `KRPC.TypeCode` (#1488)

## experimental/ksa

- **Breaking:** Add `KRPC.Services`, which returns the service definitions as structures, and make
  `KRPC.GetServices` internal (#1488)
- Add `Event`, `ProcedureCall`, `Stream` and `Services` to `KRPC.TypeCode` (#1488)

## client/js

- **Breaking:** Stop exporting the `schema` protobuf types (#1488)

## tools/krpctools

- **Breaking:** Write the service definitions as the HTTP server's JSON form of `KRPC.Services`,
  which `krpc-clientgen` and `krpc-docgen` read (#1488)
