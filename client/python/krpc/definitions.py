from __future__ import annotations

from collections.abc import Callable, Hashable, Iterable, Iterator
from typing import (
    TYPE_CHECKING,
    NamedTuple,
    TypeVar,
)

import krpc.schema.KRPC_pb2 as KRPC
from krpc.decoder import Decoder
from krpc.error import EncodingError
from krpc.types import (
    EnumerationType,
    StructType,
    TypeBase,
    Types,
    contained_types,
)

if TYPE_CHECKING:
    from krpc.connection import Connection


CLASS = "class"
ENUMERATION = "enumeration"
EXCEPTION = "exception"
STRUCT = "struct"

# The kind of definition that each named protocol buffer type refers to
_KIND_FROM_CODE = {
    KRPC.Type.CLASS: CLASS,
    KRPC.Type.ENUMERATION: ENUMERATION,
    KRPC.Type.STRUCT: STRUCT,
}

# The key a definition is identified by, and that a reference to one resolves against
Key = tuple[str, str, str]

Node = TypeVar("Node")
NodeKey = TypeVar("NodeKey", bound=Hashable)


# The kinds of member a procedure is
PROCEDURE = "procedure"
METHOD = "method"
STATIC_METHOD = "static_method"
GETTER = "getter"
SETTER = "setter"


class Member(NamedTuple):
    """A procedure of a service, as the member it is. The procedure is named as a call names
    it, and a class member's takes the instance as its first parameter."""

    kind: str
    class_name: str | None
    name: str
    procedure: KRPC.Procedure


def members(service: KRPC.Service) -> Iterator[Member]:
    """The procedures of a service and of its classes, from the tree of its definitions"""
    yield from _members(service.service_procedures, [], service.properties, None, None)
    for cls in service.classes:
        this = KRPC.Parameter(
            name="this",
            type=KRPC.Type(code=KRPC.Type.CLASS, service=service.name, name=cls.name),
        )
        yield from _members(
            cls.methods, cls.static_methods, cls.properties, cls.name, this
        )


def _members(
    methods: Iterable[KRPC.Procedure],
    static_methods: Iterable[KRPC.Procedure],
    properties: Iterable[KRPC.Property],
    class_name: str | None,
    this: KRPC.Parameter | None,
) -> Iterator[Member]:
    """The members of a service, or of a class with this its instance"""
    instance = [] if this is None else [this]
    for method in methods:
        procedure = KRPC.Procedure()
        procedure.CopyFrom(method)
        procedure.name = method.procedure
        if this is not None:
            del procedure.parameters[:]
            procedure.parameters.extend([this, *method.parameters])
        kind = PROCEDURE if class_name is None else METHOD
        yield Member(kind, class_name, method.name, procedure)
    for method in static_methods:
        procedure = KRPC.Procedure()
        procedure.CopyFrom(method)
        procedure.name = method.procedure
        yield Member(STATIC_METHOD, class_name, method.name, procedure)
    for prop in properties:
        if prop.HasField("getter"):
            getter = _accessor(prop, prop.getter, instance)
            getter.return_type.CopyFrom(prop.type)
            yield Member(GETTER, class_name, prop.name, getter)
        if prop.HasField("setter"):
            setter = _accessor(prop, prop.setter, instance)
            setter.parameters.add(name="value", type=prop.type)
            yield Member(SETTER, class_name, prop.name, setter)


def _accessor(
    prop: KRPC.Property, accessor: KRPC.Accessor, instance: list[KRPC.Parameter]
) -> KRPC.Procedure:
    """A property accessor as a procedure"""
    return KRPC.Procedure(
        name=accessor.procedure,
        procedure=accessor.procedure,
        id=accessor.id,
        parameters=instance,
        game_scenes=accessor.game_scenes,
        documentation=prop.documentation,
        deprecated=accessor.deprecated,
        deprecated_reason=accessor.deprecated_reason,
        multi_tick=accessor.multi_tick,
        required_mods=accessor.required_mods,
    )


class Definition:
    """Something a service defines - a class, an enumeration or an exception - together with
    the types it refers to and how to register it in a type registry.

    Whatever a set of definitions was read from builds these, and register_all registers them
    in an order in which a definition is only registered once everything it refers to is.
    """

    def __init__(
        self,
        kind: str,
        service: str,
        name: str,
        references: Iterable[KRPC.Type],
        register: Callable[[Types], None],
    ) -> None:
        self.kind = kind
        self.service = service
        self.name = name
        self.references = list(references)
        self.register = register

    @property
    def key(self) -> Key:
        return (self.kind, self.service, self.name)

    def __str__(self) -> str:
        return "%s %s.%s" % (self.kind, self.service, self.name)


def register_all(types: Types, definitions: Iterable[Definition]) -> None:
    """Register the given definitions in the given type registry, each one after everything it
    refers to, so that every type in the registry can be used without regard to the order the
    definitions arrived in.

    Raises a RuntimeError if a definition refers to something none of the given definitions
    define, or if they refer to each other in a cycle."""
    index: dict[Key, Definition] = {}
    for definition in definitions:
        if definition.key in index:
            raise RuntimeError("%s is defined more than once" % definition)
        index[definition.key] = definition

    # A structure can hold itself through a list. A structure type is created before its
    # fields are set, so a definition does not wait on a structure it holds in a list
    def dependencies(definition: Definition) -> Iterator[Definition]:
        for (kind, service, name), in_list in _referenced_keys(definition.references):
            referenced = index.get((kind, service, name))
            if referenced is None:
                raise RuntimeError(
                    "%s refers to the %s %s.%s, which none of the given service "
                    "definitions define" % (definition, kind, service, name)
                )
            if not (in_list and kind == STRUCT):
                yield referenced

    for definition in topological_order(index.values(), lambda x: x.key, dependencies):
        definition.register(types)


def topological_order(
    nodes: Iterable[Node],
    key: Callable[[Node], NodeKey],
    dependencies: Callable[[Node], Iterable[Node]],
) -> list[Node]:
    """Return the given nodes, and the nodes they depend on, ordered so that every node follows
    everything it depends on. Nodes that depend on nothing keep the order they were given in.

    Raises a RuntimeError if the dependencies contain a cycle."""
    ordered: list[Node] = []
    ordered_keys: set[NodeKey] = set()
    path: list[Node] = []
    path_keys: set[NodeKey] = set()

    def visit(node: Node) -> None:
        node_key = key(node)
        if node_key in ordered_keys:
            return
        if node_key in path_keys:
            start = next(i for i, x in enumerate(path) if key(x) == node_key)
            cycle = " -> ".join(str(x) for x in path[start:] + [node])
            raise RuntimeError("Cyclic dependency: " + cycle)
        path.append(node)
        path_keys.add(node_key)
        for dependency in dependencies(node):
            visit(dependency)
        path.pop()
        path_keys.remove(node_key)
        ordered.append(node)
        ordered_keys.add(node_key)

    for node in nodes:
        visit(node)
    return ordered


def decode_default_value(
    connection: Connection | None, value: bytes, typ: TypeBase, location: str
) -> object:
    """Decode the default value of a parameter from the encoded form a definition carries it in.

    location names the parameter the value belongs to, for example
    'TestService.EnumDefault parameter x', and is included in the error raised when the value
    cannot be decoded."""
    _check_registered(typ, location)
    try:
        return Decoder.decode(connection, value, typ)
    except (ValueError, EncodingError) as exn:
        raise RuntimeError("%s: %s" % (location, exn)) from exn


def _check_registered(typ: TypeBase, location: str) -> None:
    """Raise a RuntimeError if the given type, or a type it contains, is an enumeration whose
    values, or a structure whose fields, were never registered and are therefore unknown."""
    for contained in contained_types(typ):
        if isinstance(contained, EnumerationType) and not contained.has_values:
            kind = "enumeration"
        elif isinstance(contained, StructType) and not contained.has_fields:
            kind = "struct"
        else:
            continue
        service = contained.protobuf_type.service
        raise RuntimeError(
            "%s has the %s %s.%s in its type, but the definitions for service "
            "%s were not provided"
            % (location, kind, service, contained.protobuf_type.name, service)
        )


def _referenced_keys(
    protobuf_types: Iterable[KRPC.Type], in_list: bool = False
) -> Iterator[tuple[Key, bool]]:
    """The definitions that the given types refer to, including those they refer to through a
    collection type, each with whether it is inside a list."""
    for protobuf_type in protobuf_types:
        kind = _KIND_FROM_CODE.get(protobuf_type.code)
        if kind is not None:
            yield (kind, protobuf_type.service, protobuf_type.name), in_list
        yield from _referenced_keys(
            protobuf_type.types, in_list or protobuf_type.code == KRPC.Type.LIST
        )
