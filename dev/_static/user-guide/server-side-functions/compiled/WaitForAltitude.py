import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
flight = vessel.flight()


# [docs]
def altitude_after_climb() -> float:
    # Wait on the server for the vessel to climb past 1000 m
    krpc.wait_until(lambda: flight.mean_altitude > 1000)
    # Then wait 50 physics ticks, one second of game time
    krpc.wait_ticks(50)
    return flight.mean_altitude


altitude = conn.run(altitude_after_climb)
print("Altitude a second after 1000m: %.0fm" % altitude)
# [/docs]
