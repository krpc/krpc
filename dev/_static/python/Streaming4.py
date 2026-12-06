import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
flight_info = vessel.flight()
altitude = conn.add_stream(lambda: flight_info.mean_altitude)
while True:
    print(altitude())
