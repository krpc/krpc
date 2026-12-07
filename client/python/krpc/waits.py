"""Waits for a server side function. The function compiler recognizes these
functions, and each compiles to a wait the server makes while it runs the
function. Called in any other code, they raise an error."""

from __future__ import annotations

from collections.abc import Callable


def wait_ticks(ticks: int) -> None:
    """Wait for the given number of ticks, in a server side function."""
    raise RuntimeError("krpc.wait_ticks can only be called in a server side function")


def wait_until(condition: Callable[[], bool], timeout_ticks: int = 0) -> None:
    """Wait until a condition holds, in a server side function. The condition is a
    lambda, evaluated by the server in each tick. A timeout of 0 waits for as
    long as it takes, and a function that times out fails."""
    raise RuntimeError("krpc.wait_until can only be called in a server side function")
