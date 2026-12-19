import time

import krpc

conn = krpc.connect()
vessel = conn.space_center.active_vessel
control = vessel.control
abort = conn.add_stream(lambda: control.abort)


def check_abort1(x):
    print("Abort 1 called with a value of", x)


def check_abort2(x):
    print("Abort 2 called with a value of", x)


abort.add_callback(check_abort1)
abort.add_callback(check_abort2)

# Keep the program running, while the callbacks are called
while True:
    time.sleep(1)
