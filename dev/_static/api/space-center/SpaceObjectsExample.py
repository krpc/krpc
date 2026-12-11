import krpc

conn = krpc.connect(name="Space Objects Example")
for vessel in conn.space_center.space_objects:
    space_object = vessel.space_object
    if not space_object.tracked:
        space_object.start_tracking()
        print("Tracking", vessel.name)
