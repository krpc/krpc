"""Support utilities for compiling Python functions into server side
expressions: an index of the procedures provided by the server, and helpers
for working with protocol buffer type messages."""

from __future__ import annotations

from collections.abc import Iterable, Sequence
from typing import TYPE_CHECKING, NamedTuple

import krpc.schema.KRPC_pb2 as KRPC
from krpc.service import METHOD, STATIC_METHOD, _member_name
from krpc.types import RemoteObject

if TYPE_CHECKING:
    from krpc.connection import Connection
    from krpc.services.krpc import Expression
    from krpc.services.krpc import Type as RemoteType


NUMERIC_CODES = (
    KRPC.Type.DOUBLE,
    KRPC.Type.FLOAT,
    KRPC.Type.SINT32,
    KRPC.Type.SINT64,
    KRPC.Type.UINT32,
    KRPC.Type.UINT64,
)


# The name each numeric type is known by, used when reporting a value that
# would narrow one
NUMERIC_NAMES = {
    KRPC.Type.DOUBLE: "double",
    KRPC.Type.FLOAT: "float",
    KRPC.Type.SINT32: "int",
    KRPC.Type.SINT64: "long",
    KRPC.Type.UINT32: "uint",
    KRPC.Type.UINT64: "ulong",
}


class Result:
    """The result of compiling an AST node: either a value known at compile
    time, or a server side expression along with the protocol buffer type of
    the value it evaluates to, when known."""

    def __init__(
        self,
        value: object = None,
        is_value: bool = False,
        expression: Expression | None = None,
        ptype: KRPC.Type | None = None,
    ):
        self.value = value
        self.is_value = is_value
        self._expression = expression
        self.ptype = ptype

    @property
    def expression(self) -> Expression:
        """The server side expression, which a value known at compile time
        lacks."""
        if self._expression is None:
            raise TypeError("a value known at compile time has no expression")
        return self._expression


def build_ptype(code: int, types: list[KRPC.Type] | None = None) -> KRPC.Type:
    """Build a protocol buffer type message"""
    typ = KRPC.Type()
    typ.code = code  # pyright: ignore[reportAttributeAccessIssue]
    if types:
        typ.types.extend(types)
    return typ


# The kinds of accessor the index keys a procedure by, with METHOD and STATIC_METHOD
GETTER = "getter"
SETTER = "setter"


class Signature(NamedTuple):
    """A procedure as a call sees it: the name the call gives it, its parameters with the
    instance of a class member first, and its return type"""

    name: str
    parameters: list[KRPC.Parameter]
    return_type: KRPC.Type | None


def _signature(method: KRPC.Procedure, instance: list[KRPC.Parameter]) -> Signature:
    return_type = method.return_type if method.HasField("return_type") else None
    return Signature(method.procedure, [*instance, *method.parameters], return_type)


class Metadata:
    """An index of the procedures provided by the server, keyed by service,
    class and pythonic member name. Built from the service definitions
    reported by the server."""

    def __init__(self, connection: Connection):
        # (service, class name or None, Python member name, kind) -> procedure
        # where kind is 'getter', 'setter', 'method' or 'static_method'. A service
        # procedure is a method of no class
        self.members: dict[tuple[str, str | None, str, str], tuple[str, Signature]] = {}
        # (service, structure name) -> the names the structure declares its fields
        # with, in order. A field is named to the server by the name it is declared
        # with, which can differ from the pythonic name of a value's attribute
        self.struct_fields: dict[tuple[str, str], list[str]] = {}
        # (service, exception name) of every exception the services declare
        self.exceptions: list[tuple[str, str]] = []
        # (service, exception name) -> the exception's mapped type, where it has one
        self.mapped_types: dict[tuple[str, str], str] = {}
        # (service, procedure name) -> procedure
        self.procedures: dict[tuple[str, str], Signature] = {}
        for service in connection._get_services().services:
            for exception in service.exceptions:
                self.exceptions.append((service.name, exception.name))
                if exception.mapped_type:
                    self.mapped_types[(service.name, exception.name)] = (
                        exception.mapped_type
                    )
            for struct in service.structs:
                self.struct_fields[(service.name, struct.name)] = [
                    field.name for field in struct.fields
                ]
            self._add_members(service.name, None, service.procedures, [], [])
            self._add_properties(service.name, None, service.properties, [])
            for cls in service.classes:
                this = KRPC.Parameter(
                    name="this",
                    type=KRPC.Type(
                        code=KRPC.Type.CLASS, service=service.name, name=cls.name
                    ),
                )
                self._add_members(
                    service.name, cls.name, cls.methods, cls.static_methods, [this]
                )
                self._add_properties(service.name, cls.name, cls.properties, [this])

    def _add(
        self,
        service: str,
        class_name: str | None,
        name: str,
        kind: str,
        signature: Signature,
    ) -> None:
        self.procedures[(service, signature.name)] = signature
        self.members[(service, class_name, _member_name(name), kind)] = (
            service,
            signature,
        )

    def _add_members(
        self,
        service: str,
        class_name: str | None,
        methods: Iterable[KRPC.Procedure],
        static_methods: Iterable[KRPC.Procedure],
        instance: list[KRPC.Parameter],
    ) -> None:
        for method in methods:
            self._add(
                service, class_name, method.name, METHOD, _signature(method, instance)
            )
        for method in static_methods:
            self._add(
                service, class_name, method.name, STATIC_METHOD, _signature(method, [])
            )

    def _add_properties(
        self,
        service: str,
        class_name: str | None,
        properties: Iterable[KRPC.Property],
        instance: list[KRPC.Parameter],
    ) -> None:
        for prop in properties:
            if prop.HasField("getter"):
                signature = Signature(prop.getter.procedure, instance, prop.type)
                self._add(service, class_name, prop.name, GETTER, signature)
            if prop.HasField("setter"):
                value = KRPC.Parameter(name="value", type=prop.type)
                signature = Signature(prop.setter.procedure, [*instance, value], None)
                self._add(service, class_name, prop.name, SETTER, signature)


def remote_type(
    types: type[RemoteType],
    ptype: KRPC.Type | None,
    cache: dict[bytes, RemoteType] | None = None,
) -> RemoteType:
    """Build a KRPC.Type remote object describing the given protocol buffer
    type, using the KRPC.Type factory methods. Raises ValueError for types
    that have no remote representation.

    Each factory call is a round trip to the server. A function names the same
    few types over and over, so the object built for a type is kept in cache."""
    if ptype is None:
        raise ValueError("cannot determine the type of a value")
    if cache is None:
        cache = {}
    key = ptype.SerializeToString()
    if key in cache:
        return cache[key]
    remote = _build_remote_type(types, ptype, cache)
    cache[key] = remote
    return remote


def _build_remote_type(
    types: type[RemoteType], ptype: KRPC.Type, cache: dict[bytes, RemoteType]
) -> RemoteType:
    code = ptype.code
    if ptype.nullable:
        return types.nullable_type(
            remote_type(types, with_nullable(ptype, False), cache)
        )
    if code == KRPC.Type.DOUBLE:
        return types.double()
    if code == KRPC.Type.FLOAT:
        return types.float()
    if code == KRPC.Type.SINT32:
        return types.int()
    if code == KRPC.Type.SINT64:
        return types.long()
    if code == KRPC.Type.UINT32:
        return types.uint()
    if code == KRPC.Type.UINT64:
        return types.ulong()
    if code == KRPC.Type.BOOL:
        return types.bool()
    if code == KRPC.Type.STRING:
        return types.string()
    if code == KRPC.Type.BYTES:
        return types.bytes()
    if code == KRPC.Type.CLASS:
        return types.class_type(ptype.service, ptype.name)
    if code == KRPC.Type.ENUMERATION:
        return types.enumeration_type(ptype.service, ptype.name)
    if code == KRPC.Type.STRUCT:
        return types.struct_type(ptype.service, ptype.name)
    if code == KRPC.Type.TUPLE:
        return types.tuple_type([remote_type(types, sub, cache) for sub in ptype.types])
    if code == KRPC.Type.LIST:
        return types.list_type(remote_type(types, ptype.types[0], cache))
    if code == KRPC.Type.SET:
        return types.set_type(remote_type(types, ptype.types[0], cache))
    if code == KRPC.Type.DICTIONARY:
        return types.dictionary_type(
            remote_type(types, ptype.types[0], cache),
            remote_type(types, ptype.types[1], cache),
        )
    raise ValueError("unsupported type")


def promote(left: KRPC.Type | None, right: KRPC.Type | None) -> KRPC.Type | None:
    """The type that operands of the given types are promoted to by the
    server's binary operators, following C#'s numeric promotion rules. An
    operator takes the value a nullable number or bool holds, so the result is
    not nullable. None when unknown."""
    if left is None or right is None:
        return None
    if left.code in NUMERIC_CODES and right.code in NUMERIC_CODES:
        code = common_numeric_code({left.code, right.code})
        return None if code is None else build_ptype(code)
    if left.code == KRPC.Type.BOOL and right.code == KRPC.Type.BOOL:
        return build_ptype(KRPC.Type.BOOL)
    if left == right:
        return left
    return None


def common_numeric_code(codes: set[int]) -> int | None:
    """The narrowest numeric type that every one of a set of numeric types
    widens to, or None when there is none. For two types it is C#'s binary
    numeric promotion."""
    for code in (KRPC.Type.DOUBLE, KRPC.Type.FLOAT):
        if code in codes:
            return code
    if KRPC.Type.UINT64 in codes:
        # Only an unsigned type converts to an unsigned 64 bit integer
        if codes <= {KRPC.Type.UINT32, KRPC.Type.UINT64}:
            return KRPC.Type.UINT64
        return None
    if KRPC.Type.SINT64 in codes or codes >= {KRPC.Type.SINT32, KRPC.Type.UINT32}:
        return KRPC.Type.SINT64
    if KRPC.Type.UINT32 in codes:
        return KRPC.Type.UINT32
    return KRPC.Type.SINT32


def with_nullable(ptype: KRPC.Type, nullable: bool) -> KRPC.Type:
    """A copy of a type, nullable or not at the outermost position."""
    result = KRPC.Type()
    result.CopyFrom(ptype)
    result.nullable = nullable
    return result


def same_shape(left: KRPC.Type, right: KRPC.Type) -> bool:
    """Whether two types are the same, apart from which positions are nullable."""
    return (
        left.code == right.code
        and left.service == right.service
        and left.name == right.name
        and len(left.types) == len(right.types)
        and all(same_shape(a, b) for a, b in zip(left.types, right.types))
    )


def join_ptype(left: KRPC.Type | None, right: KRPC.Type | None) -> KRPC.Type | None:
    """The type of a value that is one of two values, as the server joins the
    branches of a conditional."""
    return common_ptype([left, right])


def common_ptype(ptypes: Sequence[KRPC.Type | None]) -> KRPC.Type | None:
    """The type the server gives a value that is one of several values, such as
    the values of a collection or the values a function returns. It depends only
    on which types are present: nullable wherever any is, the widest of a set of
    numbers, and tuples and collections position by position. None when any is
    unknown, or when there is no common type."""
    known = [ptype for ptype in ptypes if ptype is not None]
    if not known or len(known) < len(ptypes):
        return None
    nullable = any(ptype.nullable for ptype in known)
    first = known[0]
    if all(ptype.code in NUMERIC_CODES for ptype in known):
        code = common_numeric_code({ptype.code for ptype in known})
        return None if code is None else with_nullable(build_ptype(code), nullable)
    if not all(
        ptype.code == first.code
        and ptype.service == first.service
        and ptype.name == first.name
        and len(ptype.types) == len(first.types)
        for ptype in known
    ):
        return None
    joined = with_nullable(first, nullable)
    del joined.types[:]
    for position in zip(*(ptype.types for ptype in known)):
        common = common_ptype(position)
        if common is None:
            return None
        joined.types.append(common)
    return joined


def is_no_more_nullable(ptype: KRPC.Type, than: KRPC.Type) -> bool:
    """Whether every nullable position of a type is also nullable in another
    type of the same shape."""
    if ptype.nullable and not than.nullable:
        return False
    return all(is_no_more_nullable(a, b) for a, b in zip(ptype.types, than.types))


# The types whose values the server holds by value, where a null is part of the
# value of the nullable form
_VALUE_TYPE_CODES = NUMERIC_CODES + (
    KRPC.Type.BOOL,
    KRPC.Type.ENUMERATION,
    KRPC.Type.STRUCT,
)


def plain_ptype(ptype: KRPC.Type) -> KRPC.Type:
    """The type the server gives a value it computes, nullable only where a
    value type is in its nullable form."""
    result = KRPC.Type()
    result.CopyFrom(ptype)

    def clear(typ: KRPC.Type) -> None:
        if typ.code not in _VALUE_TYPE_CODES:
            typ.nullable = False
        for element in typ.types:
            clear(element)

    clear(result)
    return result


def is_service_object(value: object) -> bool:
    """Whether the value is a service object, or a service class (remote
    members of dynamically created services are bound to the class)."""
    if isinstance(value, RemoteObject):
        return False
    if isinstance(value, type) and issubclass(value, RemoteObject):
        return False
    cls = value if isinstance(value, type) else type(value)
    return any(name.startswith("_build_call__") for name in dir(cls))
