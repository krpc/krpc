import time

import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
expression = conn.krpc.Expression

# [docs]
# updates = 0, kept from one evaluation to the next
updates = expression.state_variable("updates", expression.constant_int(0))
# if vessel.thrust > 0: updates += 1
# return updates
thrust = expression.call(conn.get_call(lambda: vessel.thrust))
counter = expression.block(
    [
        expression.if_then(
            expression.greater_than(thrust, expression.constant_float(0)),
            expression.assign(
                updates,
                expression.add(updates, expression.constant_int(1)),
            ),
        ),
        updates,
    ]
)

stream = conn.add_stream(counter)
# [/docs]
while True:
    print("Updates with the engines firing:", stream())
    time.sleep(1)
