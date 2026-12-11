import krpc

conn = krpc.connect()
space_center = conn.space_center
# [docs]
parts = space_center.editor.vessel.parts
for bay in parts.cargo_bays:
    bay.open = True
    print(bay.part.title)
# [/docs]
