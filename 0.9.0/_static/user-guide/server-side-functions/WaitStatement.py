import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
flight = vessel.flight()
expression = conn.krpc.Expression
mean_altitude = conn.get_call(lambda: flight.mean_altitude)
# [docs]
# Wait until the vessel climbs past 1000 m, then read its altitude
altitude = expression.call(mean_altitude)
expr = expression.block(
    [
        expression.wait_until(
            expression.greater_than(
                altitude, expression.constant_double(1000)
            ),
            expression.constant_int(0),
        ),
        altitude,
    ]
)
print(conn.run(expr))
# [/docs]
