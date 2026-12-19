import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
control = vessel.control
with conn.add_stream(lambda: control.abort) as abort:
    with abort.condition:
        while not abort():
            abort.wait()
