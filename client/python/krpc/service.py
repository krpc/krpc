from __future__ import annotations

import functools
import inspect
import keyword
import warnings
from collections import defaultdict
from collections.abc import Callable, Iterable, Iterator
from enum import Enum, Flag
from typing import (
    TYPE_CHECKING,
    Any,
    cast,
)
from xml.etree import ElementTree

import krpc.schema.KRPC_pb2 as KRPC
from krpc.declarations import Lookup, registered, type_name
from krpc.definitions import (
    CLASS,
    ENUMERATION,
    EXCEPTION,
    STRUCT,
    Definition,
    decode_default_value,
    register_all,
)
from krpc.docmath import to_text
from krpc.types import (
    DefaultArgument,
    DeprecatedDefinition,
    DynamicRemoteObject,
    DynamicType,
    TypeBase,
    Types,
    UnknownTypeError,
    check_type_is_known,
    deprecation_message,
    is_a_known_type,
    native_exception,
    warn_deprecated,
)
from krpc.utils import snake_case

if TYPE_CHECKING:
    from krpc.connection import Connection


def _as_literal(value: object, typ: TypeBase) -> str:
    if value is None:
        return "None"
    if typ.python_type is str:
        return "'" + cast(str, value) + "'"
    return str(value)


# The parameters a method takes ahead of those of its procedure. A parameter of one of these
# names takes a trailing underscore.
RESERVED_PARAMETER_NAMES = frozenset(["cls", "self"])


def _member_name(name: str) -> str:
    return _update_names(snake_case(name))[0]


def _parameter_name(name: str) -> str:
    return _update_names(snake_case(name), reserved=RESERVED_PARAMETER_NAMES)[0]


# The enumeration value name Enum rejects. The others it rejects start with _
RESERVED_ENUM_VALUE_NAMES = frozenset(["mro"])


def _enum_value_name(name: str) -> str:
    return _update_names(snake_case(name), reserved=RESERVED_ENUM_VALUE_NAMES)[0]


def _update_names(*names: str, reserved: frozenset[str] = frozenset()) -> list[str]:
    """Given a list of names, append underscores to keywords and the reserved names
    without causing names to clash"""
    newnames = []
    for name in names:
        if keyword.iskeyword(name) or name in reserved:
            name += "_"
            while name in names:
                name += "_"
        newnames.append(name)
    return newnames


def _construct_func(
    invoke: Callable,
    service_name: str,
    procedure_name: str,
    prefix_param_names: Iterable[str],
    param_names: Iterable[str],
    param_types: Iterable[TypeBase],
    param_required: Iterable[bool],
    param_default: Iterable[object | None],
    return_type: TypeBase | None,
    instance: bool = False,
) -> Callable:
    """Build function to invoke a remote procedure. With instance, the first parameter is the
    instance of a method, which keeps its name."""

    # A parameter is named in snake case, which has no upper case letter, so the names the
    # code is evaluated with take one
    prefix_param_names = list(prefix_param_names)
    param_names = list(param_names)
    first = param_names[:1] if instance else []
    param_names = first + _update_names(
        *param_names[len(first) :], reserved=RESERVED_PARAMETER_NAMES
    )

    params = []
    for name, required, default, typ in zip(
        param_names, param_required, param_default, param_types
    ):
        if not required:
            name += " = DefaultArgument(" + repr(_as_literal(default, typ)) + ")"
        params.append(name)

    invoke_args = [
        "'" + str(service_name) + "'",
        "'" + str(procedure_name) + "'",
        "[" + ",".join(param_names) + "]",
        "ParamTypes",
        "ReturnType",
    ]
    code = (
        "lambda "
        + ", ".join(prefix_param_names + params)
        + ": Invoke("
        + ", ".join(invoke_args)
        + ")"
    )
    context = {
        "Invoke": invoke,
        "DefaultArgument": DefaultArgument,
        "ParamTypes": param_types,
        "ReturnType": return_type,
    }
    fn = eval(code, context)
    # Connection.get_call_template reads the procedure the function calls
    fn._procedure = (service_name, procedure_name)
    return cast(Callable, fn)


def _parse_deprecation_reason(reason: str, service_name: str) -> str:
    """Flatten a deprecation reason to plain text. The reason may contain the
    same see-cref markup as documentation strings; references are converted to
    Python-cased dotted names, with the current service's prefix dropped to
    match the generated modules."""
    if "<" not in reason:
        return reason

    def parse_cref(ref: str) -> str:
        name = _parse_cref(ref)
        prefix = service_name + "."
        if name.startswith(prefix):
            name = name[len(prefix) :]
        return name

    parser = ElementTree.XMLParser(encoding="UTF-8")
    node = ElementTree.XML(("<doc>%s</doc>" % reason).encode("UTF-8"), parser=parser)
    return _parse_documentation_content(node, parse_cref)


def inherit_deprecation(service: KRPC.Service) -> None:
    """Deprecate each member of a deprecated service, class, enumeration or structure. A member
    with no reason of its own takes the reason of its container."""

    def inherit(member: Any, container: Any) -> None:
        if container.deprecated:
            member.deprecated = True
            member.deprecated_reason = (
                member.deprecated_reason or container.deprecated_reason
            )

    # A class's reason comes before its service's
    class_procedures: list[KRPC.Procedure | KRPC.Accessor] = []
    for cls in service.classes:
        procedures = _procedures(cls.methods, cls.static_methods, cls.properties)
        for member in procedures:
            inherit(member, cls)
        class_procedures.extend(procedures)
    for group in (
        service.classes,
        service.enumerations,
        service.structs,
        service.exceptions,
        _procedures(service.procedures, [], service.properties),
        class_procedures,
    ):
        for member in group:
            inherit(member, service)
    for enumeration in service.enumerations:
        for value in enumeration.values:
            inherit(value, enumeration)
    for struct in service.structs:
        for field in struct.fields:
            inherit(field, struct)


def _procedures(
    methods: Iterable[KRPC.Procedure],
    static_methods: Iterable[KRPC.Procedure],
    properties: Iterable[KRPC.Property],
) -> list[KRPC.Procedure | KRPC.Accessor]:
    """The methods, static methods and property accessors of a service or class"""
    result: list[KRPC.Procedure | KRPC.Accessor] = [*methods, *static_methods]
    for prop in properties:
        if prop.HasField("getter"):
            result.append(prop.getter)
        if prop.HasField("setter"):
            result.append(prop.setter)
    return result


def _deprecated_doc(doc: str, reason: str, service_name: str) -> str:
    """Prepend a deprecation notice to a constructed docstring"""
    reason = _parse_deprecation_reason(reason, service_name)
    line = "Deprecated. " + reason if reason else "Deprecated."
    return line + "\n\n" + doc if doc else line


def _wrap_deprecated(
    func: Callable,
    qualified_name: str,
    reason: str,
    service_name: str,
) -> Callable:
    """Wrap an invoker so that calling it emits a DeprecationWarning"""
    message = deprecation_message(
        qualified_name, _parse_deprecation_reason(reason, service_name)
    )

    @functools.wraps(func)
    def wrapper(*args: object, **kwargs: object) -> object:
        warn_deprecated(message)
        return func(*args, **kwargs)

    # Connection.get_call warns with it, as building a call skips the wrapper
    wrapper._deprecation = message  # pyright: ignore[reportAttributeAccessIssue]
    return wrapper


def _indent(lines: Iterable[str], level: int) -> list[str]:
    result = []
    for line in lines:
        if line:
            result.append((" " * level) + line)
        else:
            result.append(line)
    return result


def _parse_cref(ref: str) -> str:
    """Convert a service-level cref to a Python-cased dotted name"""
    if ref[0] == "M":
        refs = ref.split(".")
        refs[-1] = snake_case(refs[-1])
        ref = ".".join(refs)
    return ref[2:]


def _parse_documentation_node(
    node: ElementTree.Element,
    parse_cref: Callable[[str], str] = _parse_cref,
) -> str:
    if node.tag == "see":
        return parse_cref(node.attrib["cref"])
    if node.tag == "paramref":
        return _parameter_name(node.attrib["name"])
    if node.tag == "c":
        replace = {"true": "True", "false": "False", "null": "None"}
        if node.text in replace:
            return replace[node.text]
        return node.text or ""
    if node.tag in ("math", "unit"):
        return to_text(node.text or "", unit=node.tag == "unit")
    if node.tag == "list":
        content = "\n"
        for item in node:
            item_content = _parse_documentation_content(item[0], parse_cref)
            content += (
                "* %s\n" % "\n".join(_indent(item_content.split("\n"), 2))[2:].rstrip()
            )
        return content
    return node.text or ""


def _parse_documentation_content(
    node: ElementTree.Element,
    parse_cref: Callable[[str], str] = _parse_cref,
) -> str:
    desc = node.text or ""
    for child in node:
        desc += _parse_documentation_node(child, parse_cref)
        if child.tail:
            desc += child.tail
    return desc.strip()


def _parse_documentation(xml: str) -> str:
    if xml.strip() == "":
        return ""
    parser = ElementTree.XMLParser(encoding="UTF-8")
    root = ElementTree.XML(xml.encode("UTF-8"), parser=parser)
    summary = ""
    params = []
    returns = ""
    note = ""
    for node in root:
        if node.tag == "summary":
            summary = _parse_documentation_content(node)
        elif node.tag == "param":
            doc = _parse_documentation_content(node).replace("\n", "")
            params.append("%s: %s" % (_parameter_name(node.attrib["name"]), doc))
        elif node.tag == "returns":
            returns = "Returns:\n    %s" % _parse_documentation_content(node).replace(
                "\n", ""
            )
        elif node.tag == "remarks":
            note = "Note: %s" % _parse_documentation_content(node)
    if params:
        params_str = "Args:\n%s" % "\n".join("    " + x for x in params)
    else:
        params_str = ""
    return "\n\n".join(x for x in (summary, params_str, returns, note) if x != "")


def _documentation(member: Any, service_name: str) -> str:
    """The documentation of a service member, including a notice when it is deprecated"""
    doc = _parse_documentation(member.documentation)
    if member.deprecated:
        doc = _deprecated_doc(doc, member.deprecated_reason, service_name)
    return doc


def _same_values(
    generated: type | None, values: dict[str, dict[str, object]], flags: bool
) -> bool:
    """Whether a generated enumeration has the names and values of the server's definition,
    and is a flags enumeration when the definition is one"""
    if not (isinstance(generated, type) and issubclass(generated, Enum)):
        return False
    if issubclass(generated, Flag) != flags:
        return False
    return {name: member.value for name, member in generated.__members__.items()} == {
        name: value["value"] for name, value in values.items()
    }


def deprecation_warning(member: Any, service_name: str, qualified_name: str) -> str:
    """The text of the warning for a use of a member, or an empty string for a member that is
    not deprecated"""
    if not member.deprecated:
        return ""
    reason = _parse_deprecation_reason(member.deprecated_reason, service_name)
    return deprecation_message(qualified_name, reason)


def _instance_members(cls: KRPC.Class) -> list[tuple[str, str]]:
    """The name of each method and property of a class, with its deprecation reason"""
    result = [(x.name, x.deprecated_reason) for x in cls.methods]
    for prop in cls.properties:
        accessor = prop.getter if prop.HasField("getter") else prop.setter
        result.append((prop.name, accessor.deprecated_reason))
    return result


class ClassHierarchy:
    """The base of each class, across every service, and the instance members each class
    declares. A base that names a class no service defines is left out, so that the class
    keeps every member and derives from no other class."""

    def __init__(self, services: Iterable[KRPC.Service]) -> None:
        services = list(services)
        classes = {
            (service.name, cls.name) for service in services for cls in service.classes
        }
        self._bases: dict[tuple[str, str], tuple[str, str]] = {}
        self._members: defaultdict[tuple[str, str], set[str]] = defaultdict(set)
        for service in services:
            for cls in service.classes:
                base = (cls.base.service, cls.base.name)
                if cls.HasField("base") and base in classes:
                    self._bases[(service.name, cls.name)] = base
                self._members[(service.name, cls.name)].update(
                    name for name, _ in _instance_members(cls)
                )

    def base(self, service: str, name: str) -> tuple[str, str] | None:
        """The service and name of the base of a class, or None if it has none"""
        return self._bases.get((service, name))

    def is_inherited(self, service: str, class_name: str, member_name: str) -> bool:
        """Whether a base of a class declares the given instance member"""
        base = self.base(service, class_name)
        while base is not None:
            if member_name in self._members[base]:
                return True
            base = self._bases.get(base)
        return False


def service_definitions(
    service: KRPC.Service,
    hierarchy: ClassHierarchy,
    lookup: Lookup = registered,
) -> Iterator[Definition]:
    """The types a service defines, as records that can be registered in a type registry. An
    enumeration, structure or exception uses the generated class the lookup finds for it, when
    the server's definition matches. A class derives from its base in the hierarchy.

    A service's procedures are built from types that this or any other service defines, so
    every service's definitions are registered before any service is created."""
    name = service.name

    def register_class(
        cls: KRPC.Class, base: tuple[str, str] | None
    ) -> Callable[[Types], None]:
        doc = _documentation(cls, name)

        def register(types: Types) -> None:
            base_type = None
            if base is not None:
                base_type = types.class_type(*base).python_type
            typ = types.class_type(name, cls.name, doc, base_type)
            types.register_class_id(service.id, cls.id, typ)

        return register

    def register_enumeration(enumeration: KRPC.Enumeration) -> Callable[[Types], None]:
        doc = _documentation(enumeration, name)
        values = dict(
            (
                _enum_value_name(value.name),
                {
                    "value": value.value,
                    "doc": _documentation(value, name),
                    "deprecated": deprecation_warning(
                        value,
                        name,
                        "%s.%s.%s"
                        % (
                            name,
                            type_name(name, enumeration.name),
                            _enum_value_name(value.name),
                        ),
                    ),
                },
            )
            for value in enumeration.values
        )

        def register(types: Types) -> None:
            generated = lookup(name, enumeration.name)
            if not _same_values(generated, values, enumeration.flags):
                generated = None
            types.enumeration_type(name, enumeration.name, doc).set_values(
                values, generated, enumeration.flags
            )

        return register

    def register_exception(exception: KRPC.Exception) -> Callable[[Types], None]:
        doc = _documentation(exception, name)

        def register(types: Types) -> None:
            generated = lookup(name, exception.name)
            if not (
                isinstance(generated, type)
                and generated.__bases__ == (native_exception(exception.mapped_type),)
            ):
                generated = None
            types.exception_type(
                name, exception.name, doc, exception.mapped_type, generated
            )

        return register

    def register_struct(struct: KRPC.Struct) -> Callable[[Types], None]:
        doc = _documentation(struct, name)
        field_names = _update_names(
            *[snake_case(field.name) for field in struct.fields]
        )

        def register(types: Types) -> None:
            # A structure whose fields cannot all be resolved is left without any, so that
            # whatever names it is skipped and the service still builds
            if not all(is_a_known_type(field.type) for field in struct.fields):
                warnings.warn(
                    "Skipping the struct %s.%s, as the type of one of its fields is not a "
                    "type this client knows about" % (name, struct.name),
                    stacklevel=2,
                )
                return
            fields = [
                (field_name, types.as_type(field.type))
                for field_name, field in zip(field_names, struct.fields)
            ]
            generated = lookup(name, struct.name)
            if getattr(generated, "_fields", None) != tuple(field_names):
                generated = None
            deprecated_fields = {
                field_name: deprecation_warning(
                    field,
                    name,
                    "%s.%s.%s" % (name, type_name(name, struct.name), field_name),
                )
                for field_name, field in zip(field_names, struct.fields)
                if field.deprecated
            }
            types.struct_type(name, struct.name, doc).set_fields(
                fields, generated, deprecated_fields=deprecated_fields
            )

        return register

    # A class is registered after its base, which it derives from
    for cls in service.classes:
        base = hierarchy.base(name, cls.name)
        references = []
        if base is not None:
            references.append(
                KRPC.Type(code=KRPC.Type.CLASS, service=base[0], name=base[1])
            )
        yield Definition(CLASS, name, cls.name, references, register_class(cls, base))
    for enumeration in service.enumerations:
        yield Definition(
            ENUMERATION, name, enumeration.name, [], register_enumeration(enumeration)
        )
    for exception in service.exceptions:
        yield Definition(
            EXCEPTION, name, exception.name, [], register_exception(exception)
        )
    # A structure is registered after the definitions its field types name, as building its
    # fields resolves those types
    for struct in service.structs:
        yield Definition(
            STRUCT,
            name,
            struct.name,
            [field.type for field in struct.fields],
            register_struct(struct),
        )


def _skipping_unknown_types(
    what: str,
    build: Callable[..., None],
    *args: object,
) -> None:
    """Run one step of building a service, skipping it with a warning if it names a type this
    client does not know about, rather than failing to create the service at all. That is
    what a definition from a newer server looks like, where a member has been added whose
    type is from a later version of the protocol."""
    try:
        build(*args)
    except UnknownTypeError as exn:
        warnings.warn("Skipping %s: %s" % (what, exn), stacklevel=2)


def _undecorated(member: Any) -> Any:
    """A member without the deprecation wrappers around it, a property with its accessors
    unwrapped"""

    def unwrap(func: Callable | None) -> Callable | None:
        if func is None:
            return None
        return inspect.unwrap(func, stop=lambda f: not hasattr(f, "_deprecation"))

    if isinstance(member, _InheritedDeprecated):
        return member.original
    if isinstance(member, property):
        return property(unwrap(member.fget), unwrap(member.fset), doc=member.__doc__)
    return unwrap(member)


class _InheritedDeprecated:
    """An instance member a deprecated class inherits. On the deprecated class it is the
    member wrapped to warn, as a member of that class. On a class below it, it is the member
    the deprecated class inherits."""

    def __init__(self, cls: type, inherited: Any, wrapped: Any, original: Any) -> None:
        self._cls = cls
        self._inherited = inherited
        self._wrapped = wrapped
        # The member with no deprecation wrapper, which a class below wraps in its own
        self.original = original

    def _member(self, owner: type | None) -> Any:
        return self._wrapped if owner is self._cls else self._inherited

    def __get__(self, obj: object, owner: type | None = None) -> Any:
        owner = type(obj) if obj is not None else owner
        return self._member(owner).__get__(obj, owner)


class _InheritedDeprecatedProperty(_InheritedDeprecated):
    """A property a deprecated class inherits"""

    def __set__(self, obj: object, value: object) -> None:
        self._member(type(obj)).__set__(obj, value)


def _wrap_inherited_deprecated(
    func: Callable,
    member: Callable,
    qualified_name: str,
    reason: str,
    service_name: str,
) -> Callable:
    """Wrap a member a deprecated class inherits, keeping the member's name and
    documentation, which the call it wraps lacks"""
    wrapper = _wrap_deprecated(func, qualified_name, reason, service_name)
    wrapper.__name__ = member.__name__
    wrapper.__doc__ = member.__doc__
    return wrapper


def deprecate_inherited_members(types: Types, services: Iterable[KRPC.Service]) -> None:
    """Make each instance member that a deprecated class inherits warn when used through that
    class. Runs once every service has its members, as a base class can be in another
    service."""
    for service in services:
        for cls in service.classes:
            if cls.deprecated:
                _deprecate_inherited_members(types, service.name, cls)


def _deprecate_inherited_members(
    types: Types, service_name: str, cls: KRPC.Class
) -> None:
    """Make each instance member that a deprecated class inherits warn when used through it"""
    class_name = cls.name
    python_type = types.class_type(service_name, class_name).python_type
    for member_name, reason in _instance_members(cls):
        name = _member_name(member_name)
        if name in python_type.__dict__:
            continue
        owner = next((x for x in python_type.__mro__[1:] if name in x.__dict__), None)
        if owner is None:
            continue
        inherited = owner.__dict__[name]
        original = _undecorated(inherited)
        wrap = functools.partial(
            _wrap_inherited_deprecated,
            qualified_name="%s.%s.%s"
            % (service_name, type_name(service_name, class_name), name),
            reason=reason,
            service_name=service_name,
        )
        if isinstance(original, property):
            wrapped = property(
                original.fget and wrap(original.fget, original.fget),
                original.fset and wrap(original.fset, original.fset),
                doc=original.__doc__,
            )
            member: _InheritedDeprecated = _InheritedDeprecatedProperty(
                python_type, inherited, wrapped, original
            )
        else:
            named = (
                inherited._wrapped
                if isinstance(inherited, _InheritedDeprecated)
                else inherited
            )
            wrapped = wrap(original, named)
            member = _InheritedDeprecated(python_type, inherited, wrapped, original)
        setattr(python_type, name, member)


def load_services(
    connection: Connection, services: list[KRPC.Service], lookup: Lookup
) -> list[tuple[KRPC.Service, object]]:
    """Create the services of a connection, each with the server's definition of it.

    The types of every service are registered before any service is created: a service's
    procedures are built from types that any service may define, and a default value cannot be
    decoded before the definition of the enumeration it belongs to has been registered."""
    hierarchy = ClassHierarchy(services)
    definitions = []
    for service in services:
        inherit_deprecation(service)
        definitions.extend(service_definitions(service, hierarchy, lookup))
    register_all(connection._types, definitions)
    created = [
        (service, create_service(connection, service, hierarchy))
        for service in services
    ]
    deprecate_inherited_members(connection._types, services)
    return created


def create_service(
    connection: Connection,
    service: KRPC.Service,
    hierarchy: ClassHierarchy,
) -> object:
    """Create a new service type"""
    doc = _parse_documentation(service.documentation)
    if service.deprecated:
        doc = _deprecated_doc(doc, service.deprecated_reason, service.name)
    cls = cast(
        RemoteService,
        type(
            str(service.name),
            (RemoteService,),
            {
                "_connection": connection,
                "_name": service.name,
                "_service_name": service.name,
                "_class_name": None,
                "__doc__": doc,
            },
        ),
    )

    # Add class types to service
    for cls2 in service.classes:
        cls._add_service_class(cls2)

    # Add enumeration types to service
    for enumeration in service.enumerations:
        cls._add_service_enumeration(enumeration)

    # Add exception types to service
    for exception in service.exceptions:
        cls._add_service_exception(exception)

    # Add structure types to service
    for struct in service.structs:
        if connection._types.struct_type(service.name, struct.name).has_fields:
            cls._add_service_struct(struct)

    # Add procedures. An internal procedure is for the client library only, which calls it
    # directly
    for method in service.procedures:
        if not method.internal:
            _skipping_unknown_types(
                "%s.%s" % (service.name, method.name),
                cls._add_service_procedure,
                method,
            )

    # Add properties
    for prop in service.properties:
        _skipping_unknown_types(
            "%s.%s" % (service.name, prop.name), cls._add_service_property, prop
        )

    _add_class_members(cls, service, hierarchy)

    return cls()  # pyright: ignore[reportCallIssue]


def _add_class_members(
    cls: RemoteService, service: KRPC.Service, hierarchy: ClassHierarchy
) -> None:
    """Attach the members that a service declares for its classes to the class types. An
    instance member that a base class declares is left to the base class, so that a call goes
    through the base class's procedure."""

    def attach(
        class_name: str,
        member_name: str,
        add: Callable[..., None],
        *args: object,
        instance: bool = True,
    ) -> None:
        if instance and hierarchy.is_inherited(service.name, class_name, member_name):
            return
        _skipping_unknown_types(
            "%s.%s.%s" % (service.name, class_name, member_name),
            add,
            class_name,
            *args,
        )

    for remote_cls in service.classes:
        this = KRPC.Type(
            code=KRPC.Type.CLASS, service=service.name, name=remote_cls.name
        )
        for method in remote_cls.methods:
            attach(
                remote_cls.name,
                method.name,
                cls._add_service_class_method,
                method,
                this,
            )
        for method in remote_cls.static_methods:
            attach(
                remote_cls.name,
                method.name,
                cls._add_service_class_static_method,
                method,
                instance=False,
            )
        for prop in remote_cls.properties:
            attach(
                remote_cls.name,
                prop.name,
                cls._add_service_class_property,
                prop,
                this,
            )


class RemoteService(DynamicType):
    """Base class for service objects, created at runtime
    using information received from the server."""

    _connection: Connection
    _name: str

    # The types a service defines are registered from its definitions, before any service is
    # created, so the following take the types they were registered as and make them members of
    # the service

    @classmethod
    def _add_service_type(cls, member: Any, python_type: object) -> None:
        """Make a type a member of the service"""
        warning = deprecation_warning(
            member, cls._name, "%s.%s" % (cls._name, type_name(cls._name, member.name))
        )
        if warning:
            python_type = DeprecatedDefinition(member.name, warning, python_type)
        setattr(cls, type_name(cls._name, member.name), python_type)

    @classmethod
    def _add_service_class(cls, remote_cls: KRPC.Class) -> None:
        """Add a class type"""
        class_type = cls._connection._types.class_type(cls._name, remote_cls.name)
        cls._add_service_type(remote_cls, class_type.python_type)

    @classmethod
    def _add_service_enumeration(cls, enumeration: KRPC.Enumeration) -> None:
        """Add an enum type"""
        enumeration_type = cls._connection._types.enumeration_type(
            cls._name, enumeration.name
        )
        cls._add_service_type(enumeration, enumeration_type.python_type)

    @classmethod
    def _add_service_struct(cls, struct: KRPC.Struct) -> None:
        """Add a structure type"""
        struct_type = cls._connection._types.struct_type(cls._name, struct.name)
        cls._add_service_type(struct, struct_type.python_type)

    @classmethod
    def _add_service_exception(cls, exception: KRPC.Exception) -> None:
        """Add an exception type"""
        exception_type = cls._connection._types.exception_type(
            cls._name, exception.name, mapped_type=exception.mapped_type
        )
        cls._add_service_type(exception, exception_type)

    @classmethod
    def _known_type(cls, protobuf_type: KRPC.Type) -> TypeBase:
        """The type of a parameter, return value or property. Raises an UnknownTypeError
        before anything is built from the type, so that a member naming a structure whose
        definition was skipped is skipped along with it"""
        typ = cls._connection._types.as_type(protobuf_type)
        check_type_is_known(typ)
        return typ

    @classmethod
    def _parse_procedure(
        cls, method: KRPC.Procedure, instance: KRPC.Type | None = None
    ) -> tuple[
        list[str],
        list[TypeBase],
        list[bool],
        list[object | None],
        TypeBase | None,
    ]:
        """The names, types, whether required and default values of the parameters a call of
        a method takes, and its return type. A class member takes the instance first, as
        self."""
        param_names = [snake_case(param.name) for param in method.parameters]
        param_types = [cls._known_type(param.type) for param in method.parameters]
        return_type: TypeBase | None = None
        if not Types.is_none_type(method.return_type):
            return_type = cls._known_type(method.return_type)
        param_required = [not param.has_default_value for param in method.parameters]
        param_default: list[object | None] = []
        for param, typ in zip(method.parameters, param_types):
            if param.has_default_value and not param.default_value_is_null:
                location = "%s.%s parameter %s" % (
                    cls._name,
                    method.procedure,
                    snake_case(param.name),
                )
                param_default.append(
                    decode_default_value(
                        cls._connection, param.default_value, typ, location
                    )
                )
            else:
                param_default.append(None)
        if instance is not None:
            param_names.insert(0, "self")
            param_types.insert(0, cls._known_type(instance))
            param_required.insert(0, True)
            param_default.insert(0, None)
        return param_names, param_types, param_required, param_default, return_type

    @classmethod
    def _add_service_procedure(cls, method: KRPC.Procedure) -> None:
        """Add a procedure"""
        param_names, param_types, param_required, param_default, return_type = (
            cls._parse_procedure(method)
        )
        func = _construct_func(
            cls._connection._invoke,
            cls._name,
            method.procedure,
            ["cls"],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
        )
        build_call = _construct_func(
            cls._connection._build_call,
            cls._name,
            method.procedure,
            ["cls"],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
        )
        name = _member_name(method.name)
        doc = _parse_documentation(method.documentation)
        if method.deprecated:
            func = _wrap_deprecated(
                func, cls._name + "." + name, method.deprecated_reason, cls._name
            )
            doc = _deprecated_doc(doc, method.deprecated_reason, cls._name)
        cls._add_class_method(name, func, doc=doc)
        cls._add_class_method("_build_call__" + name, build_call)
        cls._add_class_method("_return_type__" + name, lambda cls: return_type)

    @classmethod
    def _property_doc(cls, prop: KRPC.Property) -> str:
        """The documentation of a property, with a notice when an accessor is deprecated"""
        doc = _parse_documentation(prop.documentation)
        for field in ("getter", "setter"):
            accessor = getattr(prop, field)
            if prop.HasField(field) and accessor.deprecated:
                return _deprecated_doc(doc, accessor.deprecated_reason, cls._name)
        return doc

    @classmethod
    def _add_service_property(cls, prop: KRPC.Property) -> None:
        """Add a property"""
        member_name = _member_name(prop.name)
        qualified_name = cls._name + "." + member_name
        value_type = cls._known_type(prop.type)
        getter_fn = None
        setter_fn = None
        if prop.HasField("getter"):
            getter = prop.getter
            getter_fn = _construct_func(
                cls._connection._invoke,
                cls._name,
                getter.procedure,
                ["self"],
                [],
                [],
                [],
                [],
                value_type,
            )
            if getter.deprecated:
                getter_fn = _wrap_deprecated(
                    getter_fn, qualified_name, getter.deprecated_reason, cls._name
                )
            build_call = _construct_func(
                cls._connection._build_call,
                cls._name,
                getter.procedure,
                ["self"],
                [],
                [],
                [],
                [],
                value_type,
            )
            cls._add_method("_build_call__" + member_name, build_call)
            cls._add_method("_return_type__" + member_name, lambda self: value_type)
        if prop.HasField("setter"):
            setter = prop.setter
            setter_fn = _construct_func(
                cls._connection._invoke,
                cls._name,
                setter.procedure,
                ["self"],
                ["value"],
                [value_type],
                [True],
                [None],
                None,
            )
            if setter.deprecated:
                setter_fn = _wrap_deprecated(
                    setter_fn, qualified_name, setter.deprecated_reason, cls._name
                )
            build_set_call = _construct_func(
                cls._connection._build_call,
                cls._name,
                setter.procedure,
                ["self"],
                ["value"],
                [value_type],
                [True],
                [None],
                None,
            )
            cls._add_method("_build_call_set__" + member_name, build_set_call)
        cls._add_property(
            member_name, getter_fn, setter_fn, doc=cls._property_doc(prop)
        )

    @classmethod
    def _add_service_class_method(
        cls, class_name: str, method: KRPC.Procedure, instance: KRPC.Type
    ) -> None:
        """Add a method to a class"""
        class_cls = cast(
            DynamicRemoteObject,
            cls._connection._types.class_type(cls._name, class_name).python_type,
        )
        param_names, param_types, param_required, param_default, return_type = (
            cls._parse_procedure(method, instance)
        )
        func = _construct_func(
            cls._connection._invoke,
            cls._name,
            method.procedure,
            [],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
            instance=True,
        )
        build_call = _construct_func(
            cls._connection._build_call,
            cls._name,
            method.procedure,
            [],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
            instance=True,
        )
        name = _member_name(method.name)
        doc = _parse_documentation(method.documentation)
        if method.deprecated:
            func = _wrap_deprecated(
                func,
                cls._name + "." + type_name(cls._name, class_name) + "." + name,
                method.deprecated_reason,
                cls._name,
            )
            doc = _deprecated_doc(doc, method.deprecated_reason, cls._name)
        class_cls._add_method(name, func, doc=doc)
        class_cls._add_method("_build_call__" + name, build_call)
        class_cls._add_method("_return_type__" + name, lambda self: return_type)

    @classmethod
    def _add_service_class_static_method(
        cls, class_name: str, method: KRPC.Procedure
    ) -> None:
        """Add a static method to a class"""
        class_cls = cast(
            DynamicRemoteObject,
            cls._connection._types.class_type(cls._name, class_name).python_type,
        )
        param_names, param_types, param_required, param_default, return_type = (
            cls._parse_procedure(method)
        )
        func = _construct_func(
            cls._connection._invoke,
            cls._name,
            method.procedure,
            ["cls"],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
        )
        build_call = _construct_func(
            cls._connection._build_call,
            cls._name,
            method.procedure,
            ["cls"],
            param_names,
            param_types,
            param_required,
            param_default,
            return_type,
        )
        name = _member_name(method.name)
        doc = _parse_documentation(method.documentation)
        if method.deprecated:
            func = _wrap_deprecated(
                func,
                cls._name + "." + type_name(cls._name, class_name) + "." + name,
                method.deprecated_reason,
                cls._name,
            )
            doc = _deprecated_doc(doc, method.deprecated_reason, cls._name)
        class_cls._add_class_method(name, func, doc=doc)
        class_cls._add_class_method("_build_call__" + name, build_call)
        class_cls._add_class_method("_return_type__" + name, lambda cls: return_type)

    @classmethod
    def _add_service_class_property(
        cls, class_name: str, prop: KRPC.Property, instance: KRPC.Type
    ) -> None:
        """Add a property to a class"""
        class_cls = cast(
            DynamicRemoteObject,
            cls._connection._types.class_type(cls._name, class_name).python_type,
        )
        member_name = _member_name(prop.name)
        qualified_name = (
            cls._name + "." + type_name(cls._name, class_name) + "." + member_name
        )
        instance_type = cls._known_type(instance)
        value_type = cls._known_type(prop.type)
        getter_fn: Callable | None = None
        setter_fn: Callable | None = None
        if prop.HasField("getter"):
            getter = prop.getter
            getter_fn = _construct_func(
                cls._connection._invoke,
                cls._name,
                getter.procedure,
                [],
                ["self"],
                [instance_type],
                [True],
                [None],
                value_type,
                instance=True,
            )
            if getter.deprecated:
                getter_fn = _wrap_deprecated(
                    getter_fn, qualified_name, getter.deprecated_reason, cls._name
                )
            build_call = _construct_func(
                cls._connection._build_call,
                cls._name,
                getter.procedure,
                [],
                ["self"],
                [instance_type],
                [True],
                [None],
                value_type,
                instance=True,
            )
            class_cls._add_method("_build_call__" + member_name, build_call)
            class_cls._add_method(
                "_return_type__" + member_name, lambda self: value_type
            )
        if prop.HasField("setter"):
            setter = prop.setter
            setter_fn = _construct_func(
                cls._connection._invoke,
                cls._name,
                setter.procedure,
                [],
                ["self", "value"],
                [instance_type, value_type],
                [True, True],
                [None, None],
                None,
                instance=True,
            )
            if setter.deprecated:
                setter_fn = _wrap_deprecated(
                    setter_fn, qualified_name, setter.deprecated_reason, cls._name
                )
            build_set_call = _construct_func(
                cls._connection._build_call,
                cls._name,
                setter.procedure,
                [],
                ["self", "value"],
                [instance_type, value_type],
                [True, True],
                [None, None],
                None,
                instance=True,
            )
            class_cls._add_method("_build_call_set__" + member_name, build_set_call)
        class_cls._add_property(
            member_name, getter_fn, setter_fn, doc=cls._property_doc(prop)
        )
