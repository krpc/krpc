## client/python

- Streams and events
  - Stream a property or method through a lambda of the one call, such as
    `lambda: flight.mean_altitude` (#1465)
  - Stream or get the call of a property setter through a `def` whose body is one assignment to
    the property, passing the value after it (#1465)
  - Take a lambda of one call in `get_call` (#1465)

## client/csharp

- Streams and events
  - Add `Connection.GetSetCall`, the call of a property setter, such as
    `GetSetCall (() => control.Pitch, 0.1f)` (#1465)
  - Name a property with `nameof` in `AddStream`, `AddEvent`, `GetCall` and `GetSetCall`
    (#1465)
  - Take a lambda reading the property in `GetSetCallTemplate` (#1465)
