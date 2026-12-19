import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
expression = conn.krpc.Expression
some_vessel = conn.space_center.vessels[0]
# [docs]
space_center = conn.space_center
target = conn.get_call(lambda: space_center.target_vessel)
expr = expression.equal(
    expression.call(target),
    expression.constant_object(krpc.get_object_id(some_vessel)),
)
event = conn.add_event(expr)
# [/docs]
