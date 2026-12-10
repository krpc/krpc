from __future__ import annotations

from typing import TYPE_CHECKING

if TYPE_CHECKING:
    import krpc.schema.KRPC_pb2 as KRPC


class Procedure:
    """A call of a remote procedure, as a Call or a CallTemplate, which Expression.call and
    Expression.call_with_arguments take."""

    __slots__ = ("_message",)

    def __init__(self, message: KRPC.ProcedureCall) -> None:
        self._message = message


class Call(Procedure):
    """A call of a remote procedure with its arguments, returned by Connection.get_call."""

    __slots__ = ()


class CallTemplate(Procedure):
    """A call of a remote procedure with no arguments, returned by
    Connection.get_call_template."""

    __slots__ = ()
