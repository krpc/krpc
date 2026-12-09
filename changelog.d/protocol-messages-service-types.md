## server

- Writing services
  - **Breaking:** Return `KRPC.Service.Event` from a procedure that returns an event, in place
    of `Event.Message`, which is removed (#1485)
  - Add `KRPC.Service.Call`, the parameter type of a call a client passes, such as the
    argument of `KRPC.Expression.Call` (#1485)

## experimental/ksa

- Mod
  - **Breaking:** Return `KRPC.Service.Event` from a procedure that returns an event, in place
    of `Event.Message`, which is removed (#1485)
  - Add `KRPC.Service.Call`, the parameter type of a call a client passes, such as the
    argument of `KRPC.Expression.Call` (#1485)
