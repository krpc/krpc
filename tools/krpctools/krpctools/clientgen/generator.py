import collections
import copy
import functools
import operator
import re
from typing import Generic, TypeVar

import jinja2

from krpc.definitions import topological_order
from krpc.types import (
    DictionaryType,
    EventType,
    SetType,
    StructType,
    TupleType,
)
from krpc.utils import lower_camel_case, snake_case

from ..definitions import ACCESSORS, calls, members, procedure_of
from ..lang.language import Language, string_literal
from ..utils import (
    as_type,
    decode_default_value,
    indent,
    is_nullable,
    single_line,
)
from .crefs import resolve_cref
from .docparser import flatten_deprecation_reason

LanguageT = TypeVar("LanguageT", bound=Language)

_RETURNS = re.compile(r"\s*<returns>.*?</returns>", re.DOTALL)


# The kinds of member a procedure is
PROCEDURE = "procedure"
GETTER = "getter"
SETTER = "setter"
METHOD = "method"
STATIC_METHOD = "static_method"
CLASS_GETTER = "class_getter"
CLASS_SETTER = "class_setter"


def classify(procedure):
    """The kind of member a call's procedure is, its class, and the member's name on the
    server. A class's property accessor is called through an object."""
    kind, cls = procedure["kind"], procedure["class"]
    if cls is not None and kind in ACCESSORS:
        kind = "class_" + kind
    return kind, cls, procedure["member"]


def inherit_deprecation(defs):
    """A copy of the definitions of a service, where each member of a deprecated service,
    class, enumeration or structure is deprecated. A member with no reason of its own takes
    the reason of its container."""

    def inherit(member, container):
        if container.get("deprecated"):
            member["deprecated"] = True
            if not member.get("deprecated_reason"):
                member["deprecated_reason"] = container.get("deprecated_reason", "")

    def procedures(cls):
        """The methods, static methods and property accessors of the service or a class"""
        return [procedure_of(kind, x) for kind, _, x in members(defs, cls)]

    defs = copy.deepcopy(defs)
    # A class's reason comes before its service's
    for name, cls in defs["classes"].items():
        for procedure in procedures(name):
            inherit(procedure, cls)
            inherit(procedure, defs)
    for procedure in procedures(None):
        inherit(procedure, defs)
    for kind in ("classes", "enumerations", "structs", "exceptions"):
        for member in defs.get(kind, {}).values():
            inherit(member, defs)
    for enumeration in defs.get("enumerations", {}).values():
        for value in enumeration["values"]:
            inherit(value, enumeration)
    for struct in defs.get("structs", {}).values():
        for field in struct["fields"]:
            inherit(field, struct)
    return defs


class Generator(Generic[LanguageT]):
    language: LanguageT
    # Whether the generated code includes the code of the other services whose types it uses
    includes_services = False

    def __init__(self, macro_template, service, definitions, includes=None):
        self._macro_template = macro_template
        self._service = service
        self._definitions = definitions
        self._defs = inherit_deprecation(definitions.services[service])
        # The procedures of the service by the name a call gives them
        self._calls = calls(service, self._defs)
        # The path the generated code of another service is included by, keyed by service
        self._includes = includes or {}
        # The registry every service in the definitions was registered in, so that a type
        # another service defines resolves to what that service defines it as
        self.types = definitions.types
        # The procedures of each class's members, by service and class name
        self._class_procedures = {}

    @property
    def service_name(self):
        return self._service

    def parse_context(self, context):
        raise NotImplementedError

    def parse_documentation(self, documentation):
        raise NotImplementedError

    def generate(self):
        context = self.parse_context(self.generate_context())
        loader = jinja2.FileSystemLoader(searchpath="./")
        env = jinja2.Environment(
            loader=loader,
            trim_blocks=True,
            lstrip_blocks=True,
            undefined=jinja2.StrictUndefined,
        )
        env.filters["snake_case"] = snake_case
        env.filters["lower_camel_case"] = lower_camel_case
        env.filters["indent"] = indent
        env.filters["singleline"] = single_line
        env.filters["string_literal"] = string_literal
        template = env.from_string(self._macro_template)
        content = template.render(context)
        return content.rstrip() + "\n"

    # Separator between name parts when flattening a cref to a plain name
    plain_cref_separator = "."

    @staticmethod
    def parse_plain_cref_member(name):
        return name

    def parse_plain_cref(self, cref):
        """Convert a service-level cref to a plain language-specific name for
        embedding in deprecation messages. The current service's prefix is
        dropped and the member name (the last part of M: crefs) is converted
        to the language's naming convention."""
        name = cref[2:]
        prefix = self._service + "."
        if name.startswith(prefix):
            name = name[len(prefix) :]
        parts = name.split(".")
        if cref[0] == "M":
            parts[-1] = self.parse_plain_cref_member(parts[-1])
        return self.plain_cref_separator.join(parts)

    def parse_property_documentation(self, procedure):
        """The documentation of a property, and of its setter, which returns nothing"""
        documentation = procedure["documentation"]
        return {
            "documentation": self.parse_documentation(documentation),
            "setter_documentation": self.parse_documentation(
                _RETURNS.sub("", documentation)
            ),
        }

    def parse_cref(self, cref):
        """A cref in documentation, as a reference to what it names in the generated code, or
        None if the definitions do not define it"""
        target = resolve_cref(cref, self._definitions.services)
        return None if target is None else self.format_cref(target)

    def format_cref(self, target):
        """A reference to the target of a cref, as the generated documentation links to it"""
        raise NotImplementedError

    def mapped_type(self, target):
        """The mapped type of the exception a cref refers to, or an empty string"""
        exceptions = self._definitions.services[target.service].get("exceptions", {})
        return exceptions[target.type].get("mapped_type", "")

    def parse_deprecation_reason(self, reason):
        """Flatten a deprecation reason to plain text, mapping cref markup to
        language-specific names."""
        return flatten_deprecation_reason(reason, self.parse_plain_cref)

    def generate_context_parameters(self, name, procedure):
        parameters = []
        for parameter in procedure["parameters"]:
            typ = as_type(self.types, parameter["type"])
            info = {
                "name": self.parse_parameter_name(parameter["name"]),
                "type": self.parse_parameter_type(typ),
            }
            if "default_value" in parameter:
                location = "%s.%s parameter %s" % (
                    self._service,
                    name,
                    parameter["name"],
                )
                value = decode_default_value(parameter["default_value"], typ, location)
                info["default_value"] = self.parse_default_value(value, typ)
            info["nullable"] = typ.nullable
            parameters.append(info)
        return parameters

    def _get_defs(self, key):
        return self._defs.get(key, {}).items()

    def referenced_services(self):
        """The other services whose types the procedures and structures of the service use,
        or whose classes its classes derive from"""
        services = set()

        def add(typ):
            if "service" in typ:
                services.add(typ["service"])
            for value_type in typ.get("types", []):
                add(value_type)

        for procedure in self._calls.values():
            for parameter in procedure["parameters"]:
                add(parameter["type"])
            if "return_type" in procedure:
                add(procedure["return_type"])
        for _, struct in self._get_defs("structs"):
            for field in struct["fields"]:
                add(field["type"])
        for name, _ in self._get_defs("classes"):
            base = self.class_base(self._service, name)
            if base is not None:
                services.add(base[0])
        services.discard(self._service)
        return services

    def includes(self):
        """The include paths of the referenced services"""
        if not self.includes_services:
            return []
        services = self.referenced_services()
        for service in sorted(services):
            if service not in self._includes:
                raise RuntimeError(
                    "%s uses the types of service %s, but its include path was not provided"
                    % (self._service, service)
                )
        return sorted(self._includes[service] for service in services)

    def class_base(self, service, class_name):
        """The service and name of the base of a class, or None if it has none. Raises an
        error for a base the definitions do not hold, as the stubs would give its objects the
        wrong class"""
        services = self._definitions.services
        cls = services.get(service, {}).get("classes", {}).get(class_name, {})
        base = cls.get("base", "")
        if not base:
            return None
        base_service, _, base_name = base.partition(".")
        if base_service not in services:
            raise RuntimeError(
                "%s.%s derives from %s, but the definitions of service %s were not provided"
                % (service, class_name, base, base_service)
            )
        if base_name not in services[base_service].get("classes", {}):
            raise RuntimeError(
                "%s.%s derives from %s, which the definitions of service %s do not hold"
                % (service, class_name, base, base_service)
            )
        return (base_service, base_name)

    def class_ancestors(self, service, class_name):
        """The service and name of each base of a class, nearest first"""
        seen = set()
        base = self.class_base(service, class_name)
        while base is not None:
            if base in seen:
                raise RuntimeError(
                    "The base classes of %s.%s form a cycle" % (service, class_name)
                )
            yield base
            seen.add(base)
            base = self.class_base(*base)

    def class_procedures(self, service, class_name):
        """The kind and member name of each procedure of a class's members, including
        those it inherits"""
        key = (service, class_name)
        if key not in self._class_procedures:
            self._class_procedures[key] = [
                (kind, member)
                for kind, member, _ in members(
                    self._definitions.services[service], class_name
                )
            ]
        return self._class_procedures[key]

    def has_static_methods(self, service, class_name):
        """Whether a class has a static method"""
        return any(
            kind == "static_method"
            for kind, _ in self.class_procedures(service, class_name)
        )

    def declaring_class(self, service, class_name, kind, member):
        """The service and name of the class that declares a method, or a property's getter
        or setter, of a class"""
        declaring = (service, class_name)
        for base in self.class_ancestors(service, class_name):
            if (kind, member) in self.class_procedures(*base):
                declaring = base
        return declaring

    def helper_scope(self, service, class_name):
        """The names of the members a helper of a class's member is named apart from: those
        of the class and its bases, which a helper would hide, and those of the classes of its
        service derived from it, which would hide the helper"""
        classes = [(service, class_name), *self.class_ancestors(service, class_name)]
        classes.extend(
            (service, other)
            for other in self._definitions.services[service].get("classes", {})
            if (service, class_name) in self.class_ancestors(service, other)
        )
        return set(
            self.helper_scope_name(kind, member)
            for cls in classes
            for kind, member in self.class_procedures(*cls)
        )

    def helper_scope_name(self, kind, member):
        """The name in the generated code of a member of a class, of the given kind"""
        return self.parse_name(member)

    def derive_class_bases(self, context, spec, root):
        """Derive each class from its base, named by spec(service, name), or from root, and
        leave each inherited member to the base class"""
        for cls in context["classes"].values():
            base = cls["base"]
            cls["base_spec"] = root if base is None else spec(*base)
        self.drop_inherited_members(context)

    def static_base(self, class_name):
        """The service and name of the nearest base of a class with static methods, or None"""
        return next(
            (
                ancestor
                for ancestor in self.class_ancestors(self._service, class_name)
                if self.has_static_methods(*ancestor)
            ),
            None,
        )

    @staticmethod
    def drop_inherited_members(context):
        """Leave each instance member a base class declares to that class, which calls it
        through its own procedure"""
        for cls in context["classes"].values():
            for kind in ("methods", "properties"):
                cls[kind] = collections.OrderedDict(
                    (name, info)
                    for name, info in cls[kind].items()
                    if not info["inherited"]
                )

    @staticmethod
    def ordered_classes(classes, service_name):
        """The classes of a service, each after its base when the service defines it"""

        def dependencies(name):
            base = classes[name]["base"]
            if base is not None and base[0] == service_name:
                yield base[1]

        return collections.OrderedDict(
            (name, classes[name])
            for name in topological_order(list(classes), lambda x: x, dependencies)
        )

    def is_inherited(self, class_name, kind, member):
        """Whether a base of a class declares a method, or a property accessor, of the class"""
        return self.declaring_class(self._service, class_name, kind, member) != (
            self._service,
            class_name,
        )

    def generate_context(self):
        context = {
            "service_name": self._service,
            "service_id": self._defs["id"],
            "service_documentation": self.parse_documentation(
                self._defs.get("documentation", "")
            ),
            "service_deprecated": self._defs.get("deprecated", False),
            "service_deprecated_reason": self.parse_deprecation_reason(
                self._defs.get("deprecated_reason", "")
            ),
            "procedures": {},
            "properties": {},
            "classes": {},
            "enumerations": {},
            "structs": {},
            "exceptions": {},
        }

        for name, cls in self._get_defs("classes"):
            context["classes"][name] = {
                "id": cls["id"],
                "base": self.class_base(self._service, name),
                "methods": {},
                "static_methods": {},
                "properties": {},
                "documentation": self.parse_documentation(cls["documentation"]),
                "deprecated": cls.get("deprecated", False),
                "deprecated_reason": self.parse_deprecation_reason(
                    cls.get("deprecated_reason", "")
                ),
            }

        for name, enumeration in self._get_defs("enumerations"):
            context["enumerations"][name] = {
                "id": enumeration["id"],
                "values": [
                    {
                        "name": self.language.parse_enum_value_name(x["name"]),
                        "remote_name": x["name"],
                        "value": x["value"],
                        "documentation": self.parse_documentation(x["documentation"]),
                        "deprecated": x.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            x.get("deprecated_reason", "")
                        ),
                    }
                    for x in enumeration["values"]
                ],
                "documentation": self.parse_documentation(enumeration["documentation"]),
                "flags": enumeration.get("flags", False),
                "mask": functools.reduce(
                    operator.or_, (x["value"] for x in enumeration["values"]), 0
                ),
                "deprecated": enumeration.get("deprecated", False),
                "deprecated_reason": self.parse_deprecation_reason(
                    enumeration.get("deprecated_reason", "")
                ),
            }

        for name, struct in self._get_defs("structs"):
            context["structs"][name] = {
                "id": struct["id"],
                "fields": [
                    {
                        "name": self.parse_name(x["name"]),
                        "remote_name": x["name"],
                        "krpc_type": self.as_type(x["type"]),
                        "type": self.parse_type(self.as_type(x["type"])),
                        "documentation": self.parse_documentation(x["documentation"]),
                        "deprecated": x.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            x.get("deprecated_reason", "")
                        ),
                    }
                    for x in struct["fields"]
                ],
                "documentation": self.parse_documentation(struct["documentation"]),
                "deprecated": struct.get("deprecated", False),
                "deprecated_reason": self.parse_deprecation_reason(
                    struct.get("deprecated_reason", "")
                ),
            }

        for name, exception in self._get_defs("exceptions"):
            context["exceptions"][name] = {
                "id": exception["id"],
                "documentation": self.parse_documentation(exception["documentation"]),
                "deprecated": exception.get("deprecated", False),
                "deprecated_reason": self.parse_deprecation_reason(
                    exception.get("deprecated_reason", "")
                ),
                "native": self.language.native_exception(
                    exception.get("mapped_type", "")
                ),
                "alias": self.language.exception_alias(
                    self._service, name, exception.get("mapped_type", "")
                ),
            }

        # In order of the name a call gives each procedure, which the order of the type
        # specifications the C# stubs number follows
        for name, procedure in self._calls.items():
            self._add_member(context, name, procedure)
        for owner in [context, *context["classes"].values()]:
            for prop in owner["properties"].values():
                _set_property_deprecation(prop)

        # Sort the context
        def sort_dict(x):
            return collections.OrderedDict(sorted(x.items(), key=lambda x: x[0]))

        context["procedures"] = sort_dict(context["procedures"])
        context["properties"] = sort_dict(context["properties"])
        context["enumerations"] = sort_dict(context["enumerations"])
        context["structs"] = _ordered_structs(
            sort_dict(context["structs"]), self.service_name
        )
        context["classes"] = sort_dict(context["classes"])
        context["exceptions"] = sort_dict(context["exceptions"])
        for cls in context["classes"].values():
            cls["methods"] = sort_dict(cls["methods"])
            cls["static_methods"] = sort_dict(cls["static_methods"])
            cls["properties"] = sort_dict(cls["properties"])

        context["includes"] = self.includes()
        return context

    def _add_member(self, context, name, procedure):
        """Add a method, static method or property accessor of the service, or of one of its
        classes, to the context. An instance member of a class records whether a base class
        declares it."""
        kind, class_name, member = (
            procedure["kind"],
            procedure["class"],
            procedure["member"],
        )
        return_type = self.get_return_type(procedure)
        owner = context if class_name is None else context["classes"][class_name]
        entry = {
            "procedure": procedure,
            "remote_name": name,
            "remote_id": procedure["id"],
            "deprecated": procedure.get("deprecated", False),
            "deprecated_reason": self.parse_deprecation_reason(
                procedure.get("deprecated_reason", "")
            ),
        }
        if kind in ACCESSORS:
            property_name = self.parse_name(member)
            known = property_name in owner["properties"]
            # The type specifications the C# stubs number follow these calls
            value = None
            if kind == "setter" and (class_name is None or not known):
                value = self.generate_context_parameters(name, procedure)[-1]
            if not known:
                owner["properties"][property_name] = {
                    "type": (
                        self.parse_return_type(return_type)
                        if value is None
                        else value["type"]
                    ),
                    "return_is_nullable": (
                        is_nullable(return_type) if value is None else value["nullable"]
                    ),
                    "getter": None,
                    "setter": None,
                    **self.parse_property_documentation(procedure),
                }
                if class_name is not None:
                    owner["properties"][property_name]["inherited"] = self.is_inherited(
                        class_name, kind, member
                    )
            if kind == "getter":
                entry["returns"] = returns_kind(return_type)
            owner["properties"][property_name][kind] = entry
            return
        parameters = self.generate_context_parameters(name, procedure)
        entry.update(
            {
                # The instance is the first parameter of a method's procedure
                "parameters": parameters[1:] if kind == "method" else parameters,
                "return_type": self.parse_return_type(return_type),
                "return_is_nullable": is_nullable(return_type),
                "returns": returns_kind(return_type),
                "documentation": self.parse_documentation(procedure["documentation"]),
            }
        )
        if kind == "procedure":
            context["procedures"][self.parse_name(member)] = entry
        elif kind == "method":
            entry["inherited"] = self.is_inherited(class_name, kind, member)
            owner["methods"][self.parse_name(member)] = entry
        else:
            owner["static_methods"][self.parse_name(member)] = entry

    def as_type(self, type_info):
        """Convert a type parsed from the service definitions into a type object"""
        return as_type(self.types, type_info)

    def get_return_type(self, procedure):
        if "return_type" not in procedure:
            return None
        return as_type(self.types, procedure["return_type"])

    def parse_name(self, name):
        return self.language.parse_name(name)

    def parse_parameter_name(self, name):
        return self.language.parse_parameter_name(name)

    def parse_type(self, typ):
        return self.language.parse_type(typ)

    def parse_return_type(self, typ):
        return self.parse_type(typ)

    def parse_parameter_type(self, typ):
        return self.parse_type(typ)

    def parse_default_value(self, value, typ):
        return self.language.parse_default_value(value, typ)


def _set_property_deprecation(prop):
    """Set the deprecation of a property as a whole, which a language with one declaration
    for both accessors gives the declaration: deprecated where every accessor is, for the
    same reason. Each accessor also carries its own deprecation."""
    accessors = [x for x in (prop["getter"], prop["setter"]) if x is not None]
    reasons = {x["deprecated_reason"] for x in accessors}
    prop["deprecated"] = all(x["deprecated"] for x in accessors) and len(reasons) == 1
    prop["deprecated_reason"] = (
        accessors[0]["deprecated_reason"] if prop["deprecated"] else ""
    )


def returns_kind(typ):
    """What a call returns: "event" for a call that adds an event, whose stream id the
    client registers before it reads the stream's first update, and "value" otherwise"""
    if isinstance(typ, EventType):
        return "event"
    return "value"


def is_streamed(return_type):
    """Whether a client can stream a procedure. An event is a handle to a stream, and a
    procedure that returns one is not streamed."""
    return not isinstance(return_type, EventType)


def _ordered_structs(structs, service_name):
    """The given structures, which are the ones the named service defines, ordered so that
    each follows the ones its fields carry. A generated declaration of a structure names the
    types of its fields, and C and C++ need a type to be declared before it is named. A
    structure held in a list needs only a forward declaration, so the order leaves those
    out, as a structure can hold itself through a list."""

    def dependencies(item):
        _, struct = item
        names = set()
        for field in struct["fields"]:
            names.update(_struct_names_in(field["krpc_type"]))
        return [
            (name, structs[name])
            for service, name in sorted(names)
            if service == service_name and name in structs
        ]

    ordered = topological_order(structs.items(), lambda item: item[0], dependencies)
    return collections.OrderedDict(ordered)


def _struct_names_in(typ):
    """The service and name of every structure the given type is, or holds in a collection
    other than a list"""
    if isinstance(typ, StructType):
        yield (typ.protobuf_type.service, typ.protobuf_type.name)
    elif isinstance(typ, TupleType):
        for value_type in typ.value_types:
            yield from _struct_names_in(value_type)
    elif isinstance(typ, SetType):
        yield from _struct_names_in(typ.value_type)
    elif isinstance(typ, DictionaryType):
        yield from _struct_names_in(typ.key_type)
        yield from _struct_names_in(typ.value_type)
