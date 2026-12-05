## client/python

- Streams and events
  - Stream a property or method through a lambda of the one call, such as
    `lambda: flight.mean_altitude` (#1465)
  - Stream or get the call of a property setter through a `def` whose body is one assignment to
    the property, passing the value after it (#1465)
  - Take a lambda of one call in `get_call` (#1465)
