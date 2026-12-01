import collections
import copy
import functools
import operator
import re
from typing import Generic, TypeVar

import jinja2

from krpc.attributes import Attributes
from krpc.definitions import topological_order
from krpc.types import (
    DictionaryType,
    EventType,
    ListType,
    SetType,
    StreamType,
    StructType,
    TupleType,
)
from krpc.utils import lower_camel_case, snake_case

from ..lang.language import Language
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


def string_literal(text):
    """Text escaped for a double-quoted string literal, in each language clientgen writes one"""
    return text.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")


def inherit_deprecation(defs):
    """A copy of the definitions of a service, where each member of a deprecated service,
    class, enumeration or structure is deprecated. A member with no reason of its own takes
    the reason of its container."""

    def inherit(member, container):
        if container.get("deprecated"):
            member["deprecated"] = True
            if not member.get("deprecated_reason"):
                member["deprecated_reason"] = container.get("deprecated_reason", "")

    defs = copy.deepcopy(defs)
    # A class's reason comes before its service's
    for name, procedure in defs.get("procedures", {}).items():
        if Attributes.is_a_class_member(name):
            inherit(procedure, defs["classes"][Attributes.get_class_name(name)])
    for kind in ("classes", "enumerations", "structs", "exceptions", "procedures"):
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

    def generate_file(self, path):
        content = self.generate()
        with open(path, "w", encoding="utf8") as fp:
            fp.write(content)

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

        for _, procedure in self._get_defs("procedures"):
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
        """The procedures of a class's members, including those it inherits"""
        key = (service, class_name)
        if key not in self._class_procedures:
            self._class_procedures[key] = [
                name
                for name in self._definitions.services[service].get("procedures", {})
                if Attributes.is_a_class_member(name)
                and Attributes.get_class_name(name) == class_name
            ]
        return self._class_procedures[key]

    def has_static_methods(self, service, class_name):
        """Whether a class has a static method"""
        return any(
            Attributes.is_a_class_static_method(name)
            for name in self.class_procedures(service, class_name)
        )

    def declaring_class(self, service, class_name, member):
        """The service and name of the class that declares an instance member of a class,
        named as in the procedure names after the class name, such as get_Label"""
        declaring = (service, class_name)
        for base in self.class_ancestors(service, class_name):
            if "%s_%s" % (base[1], member) in self.class_procedures(*base):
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
            self.parse_name(Attributes.get_class_member_name(procedure))
            for cls in classes
            for procedure in self.class_procedures(*cls)
        )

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

    def is_inherited(self, class_name, member):
        """Whether a base of a class declares an instance member, named as in the procedure
        names after the class name, such as get_Label"""
        return self.declaring_class(self._service, class_name, member) != (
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

        for name, procedure in self._get_defs("procedures"):
            return_type = self.get_return_type(procedure)
            if Attributes.is_a_procedure(name):
                context["procedures"][self.parse_name(name)] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                    "parameters": self.generate_context_parameters(name, procedure),
                    "return_type": self.parse_return_type(return_type),
                    "return_is_nullable": is_nullable(return_type),
                    "returns": returns_kind(return_type),
                    "documentation": self.parse_documentation(
                        procedure["documentation"]
                    ),
                    "deprecated": procedure.get("deprecated", False),
                    "deprecated_reason": self.parse_deprecation_reason(
                        procedure.get("deprecated_reason", "")
                    ),
                }

            elif Attributes.is_a_property_getter(name):
                property_name = self.parse_name(Attributes.get_property_name(name))
                if property_name not in context["properties"]:
                    context["properties"][property_name] = {
                        "type": self.parse_return_type(return_type),
                        "return_is_nullable": is_nullable(return_type),
                        "getter": None,
                        "setter": None,
                        **self.parse_property_documentation(procedure),
                        "deprecated": procedure.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            procedure.get("deprecated_reason", "")
                        ),
                    }
                context["properties"][property_name]["getter"] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                    "returns": returns_kind(return_type),
                }

            elif Attributes.is_a_property_setter(name):
                property_name = self.parse_name(Attributes.get_property_name(name))
                params = self.generate_context_parameters(name, procedure)
                if property_name not in context["properties"]:
                    context["properties"][property_name] = {
                        "type": params[0]["type"],
                        "return_is_nullable": params[0]["nullable"],
                        "getter": None,
                        "setter": None,
                        **self.parse_property_documentation(procedure),
                        "deprecated": procedure.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            procedure.get("deprecated_reason", "")
                        ),
                    }
                context["properties"][property_name]["setter"] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                }

            elif Attributes.is_a_class_method(name):
                class_name = Attributes.get_class_name(name)
                method_name = self.parse_name(Attributes.get_class_member_name(name))
                params = self.generate_context_parameters(name, procedure)
                context["classes"][class_name]["methods"][method_name] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                    "parameters": params[1:],
                    "return_type": self.parse_return_type(return_type),
                    "return_is_nullable": is_nullable(return_type),
                    "returns": returns_kind(return_type),
                    "documentation": self.parse_documentation(
                        procedure["documentation"]
                    ),
                    "deprecated": procedure.get("deprecated", False),
                    "deprecated_reason": self.parse_deprecation_reason(
                        procedure.get("deprecated_reason", "")
                    ),
                }

            elif Attributes.is_a_class_static_method(name):
                class_name = Attributes.get_class_name(name)
                cls = context["classes"][class_name]
                method_name = self.parse_name(Attributes.get_class_member_name(name))
                cls["static_methods"][method_name] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                    "parameters": self.generate_context_parameters(name, procedure),
                    "return_type": self.parse_return_type(return_type),
                    "return_is_nullable": is_nullable(return_type),
                    "returns": returns_kind(return_type),
                    "documentation": self.parse_documentation(
                        procedure["documentation"]
                    ),
                    "deprecated": procedure.get("deprecated", False),
                    "deprecated_reason": self.parse_deprecation_reason(
                        procedure.get("deprecated_reason", "")
                    ),
                }

            elif Attributes.is_a_class_property_getter(name):
                class_name = Attributes.get_class_name(name)
                cls = context["classes"][class_name]
                property_name = self.parse_name(Attributes.get_class_member_name(name))
                if property_name not in cls["properties"]:
                    cls["properties"][property_name] = {
                        "type": self.parse_return_type(return_type),
                        "return_is_nullable": is_nullable(return_type),
                        "getter": None,
                        "setter": None,
                        **self.parse_property_documentation(procedure),
                        "deprecated": procedure.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            procedure.get("deprecated_reason", "")
                        ),
                    }
                cls["properties"][property_name]["getter"] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                    "returns": returns_kind(return_type),
                }

            elif Attributes.is_a_class_property_setter(name):
                class_name = Attributes.get_class_name(name)
                cls = context["classes"][class_name]
                property_name = self.parse_name(Attributes.get_class_member_name(name))
                if property_name not in cls["properties"]:
                    params = self.generate_context_parameters(name, procedure)
                    cls["properties"][property_name] = {
                        "type": params[1]["type"],
                        "return_is_nullable": params[1]["nullable"],
                        "getter": None,
                        "setter": None,
                        **self.parse_property_documentation(procedure),
                        "deprecated": procedure.get("deprecated", False),
                        "deprecated_reason": self.parse_deprecation_reason(
                            procedure.get("deprecated_reason", "")
                        ),
                    }
                cls["properties"][property_name]["setter"] = {
                    "procedure": procedure,
                    "remote_name": name,
                    "remote_id": procedure["id"],
                }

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
        # Mark the instance members a base class declares
        for class_name, cls in context["classes"].items():
            prefix = len(class_name) + 1
            for method in cls["methods"].values():
                method["inherited"] = self.is_inherited(
                    class_name, method["remote_name"][prefix:]
                )
            for prop in cls["properties"].values():
                accessor = prop["getter"] or prop["setter"]
                prop["inherited"] = self.is_inherited(
                    class_name, accessor["remote_name"][prefix:]
                )

        for cls in context["classes"].values():
            cls["methods"] = sort_dict(cls["methods"])
            cls["static_methods"] = sort_dict(cls["static_methods"])
            cls["properties"] = sort_dict(cls["properties"])

        context["includes"] = self.includes()
        return context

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


def returns_kind(typ):
    """What a call returns: "event" or "stream" for a call that adds a stream, whose id the
    client registers before it reads the stream's first update, and "value" otherwise"""
    if isinstance(typ, EventType):
        return "event"
    if isinstance(typ, StreamType):
        return "stream"
    return "value"


def _ordered_structs(structs, service_name):
    """The given structures, which are the ones the named service defines, ordered so that
    each follows the ones its fields carry. A generated declaration of a structure names the
    types of its fields, and C and C++ need a type to be declared before it is named."""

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
    """The service and name of every structure the given type is, or holds in a collection"""
    if isinstance(typ, StructType):
        yield (typ.protobuf_type.service, typ.protobuf_type.name)
    elif isinstance(typ, TupleType):
        for value_type in typ.value_types:
            yield from _struct_names_in(value_type)
    elif isinstance(typ, (ListType, SetType)):
        yield from _struct_names_in(typ.value_type)
    elif isinstance(typ, DictionaryType):
        yield from _struct_names_in(typ.key_type)
        yield from _struct_names_in(typ.value_type)
