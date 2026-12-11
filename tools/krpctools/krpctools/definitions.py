import json

from krpc.definitions import (
    CLASS,
    ENUMERATION,
    EXCEPTION,
    STRUCT,
    Definition,
    register_all,
    topological_order,
)
from krpc.types import DictionaryType, ListType, SetType, StructType, TupleType, Types

from .utils import as_protobuf_type, as_type


class Definitions:
    """The service definitions a single run of a generator was given, with a type registry in
    which everything they define is registered.

    The definitions are the value of ``KRPC.Services`` in its HTTP encoding, the form
    ``servicedefs`` writes: a list of services. Each service is held as a dictionary of its
    procedures, properties and other definitions by name, and each class as a dictionary of
    its methods, static methods and properties. ``calls`` gives the procedures as calls reach
    them.

    The registry belongs to the run rather than to the process, so that generating from one set
    of definitions does not see the types of another. An internal procedure is for client
    libraries only, so the definitions leave it out of the generated code and the docs."""

    def __init__(self, services):
        services_info = services_by_name(services)
        self._services = {
            name: _without_internal_procedures(info)
            for name, info in services_info.items()
        }
        self._types = Types()
        register_all(self._types, _definitions(services_info))

    @property
    def types(self):
        """The type registry the definitions were registered in"""
        return self._types

    @property
    def services(self):
        """The definitions themselves, keyed by service name"""
        return self._services

    def as_type(self, type_info):
        """Convert a type parsed from a service definitions file into a type object"""
        return as_type(self._types, type_info)

    @staticmethod
    def collection_types(types):
        """The structural types among the given types, and the ones they contain, innermost
        first, so that a type always follows the types it is composed of. A structure counts as
        one, as it is composed of the types of its fields in the same way. A list does not wait
        on a structure it holds, as a structure can hold itself through a list."""
        return topological_order(
            _with_contained_collection_types(types),
            lambda typ: typ.protobuf_type.SerializeToString(),
            _ordering_dependencies,
        )


def load_services(paths):
    """The services in the given definitions files by name, the last definition of each"""
    result = {}
    for path in paths:
        with open(path, encoding="utf-8") as fp:
            result.update((x["name"], x) for x in json.load(fp))
    return result


def services_by_name(services):
    """The services of a definitions file, each as a dictionary of its members by name, keyed
    by service name. Internal procedures are kept."""
    return {service["name"]: _service(service) for service in services}


def _type(info):
    """A type, with its code the protobuf name of its kind"""
    result = {"code": info["kind"].upper()}
    if info["name"]:
        result["service"] = info["service"]
        result["name"] = info["name"]
    if info["types"]:
        result["types"] = [_type(x) for x in info["types"]]
    if info["nullable"]:
        result["nullable"] = True
    return result


def _deprecation(result, info):
    if info["deprecated"]:
        result["deprecated"] = True
        result["deprecated_reason"] = info["deprecated_reason"]
    return result


def _parameter(info):
    result = {"name": info["name"], "type": _type(info["type"])}
    if info["default_value_is_null"]:
        result["default_value"] = None
    elif info["has_default_value"]:
        result["default_value"] = info["default_value"]
    return result


def _scenes_and_mods(result, info):
    if info["game_scenes"]:
        result["game_scenes"] = [x.upper() for x in info["game_scenes"]]
    if info["required_mods"]:
        result["required_mods"] = [x["mods"] for x in info["required_mods"]]


def _flags(result, info):
    """Whether a method or property accessor is deprecated, internal, takes several ticks or
    cannot be streamed"""
    _deprecation(result, info)
    if info.get("internal"):
        result["internal"] = True
    if info["multi_tick"]:
        result["multi_tick"] = True
    if info["not_streamable"]:
        result["not_streamable"] = True
    return result


def _method(info):
    """A method or static method, with the name a call gives its procedure"""
    result = {
        "procedure": info["procedure"],
        "id": info["id"],
        "parameters": [_parameter(x) for x in info["parameters"]],
    }
    if info["return_type"] is not None:
        result["return_type"] = _type(info["return_type"])
    _scenes_and_mods(result, info)
    result["documentation"] = info["documentation"]
    return _flags(result, info)


def _accessor(info):
    """A property's getter or setter, with the name a call gives its procedure"""
    result = {"procedure": info["procedure"], "id": info["id"]}
    _scenes_and_mods(result, info)
    return _flags(result, info)


def _property(info):
    result = {"type": _type(info["type"]), "documentation": info["documentation"]}
    for kind in ACCESSORS:
        if info[kind] is not None:
            result[kind] = _accessor(info[kind])
    return result


def _named(items, convert):
    """The given definitions by name, in order of name"""
    return {x["name"]: convert(x) for x in sorted(items, key=lambda x: x["name"])}


# The accessors of a property, by their kind of member
ACCESSORS = ("getter", "setter")


def procedure_of(kind, definition):
    """The method, or the accessor of the given kind of a property, that a call reaches"""
    return definition[kind] if kind in ACCESSORS else definition


def call(service, cls, kind, member, definition):
    """A member of a service, or of one of its classes, as a call reaches its procedure: the
    kind of member, its class or None, the member's name and the procedure's parameters, with
    the instance of a class member first. The definition is a method, or a property for its
    getter or setter."""
    instance = []
    if cls is not None and kind != "static_method":
        this = {"code": "CLASS", "service": service, "name": cls}
        instance = [{"name": "this", "type": this}]
    source = procedure_of(kind, definition)
    if kind in ACCESSORS:
        parameters = instance
        return_type = definition["type"]
        if kind == "setter":
            parameters = instance + [{"name": "value", "type": definition["type"]}]
            return_type = None
    else:
        parameters = instance + definition["parameters"]
        return_type = definition.get("return_type")
    result = {
        "id": source["id"],
        "kind": kind,
        "class": cls,
        "member": member,
        "parameters": parameters,
    }
    if return_type is not None:
        result["return_type"] = return_type
    for key in ("game_scenes", "required_mods"):
        if key in source:
            result[key] = source[key]
    result["documentation"] = definition["documentation"]
    for key in (
        "deprecated",
        "deprecated_reason",
        "internal",
        "multi_tick",
        "not_streamable",
    ):
        if key in source:
            result[key] = source[key]
    return result


def members(service, cls=None):
    """The methods, static methods and property accessors of a service, or of one of its
    classes, as (kind, member name, definition), where the definition of an accessor is its
    property"""
    group = service if cls is None else service["classes"][cls]
    methods = group["procedures" if cls is None else "methods"]
    for name, method in methods.items():
        yield ("procedure" if cls is None else "method"), name, method
    for name, method in group.get("static_methods", {}).items():
        yield "static_method", name, method
    for name, prop in group["properties"].items():
        for kind in ACCESSORS:
            if kind in prop:
                yield kind, name, prop


def calls(service_name, service):
    """The procedures of a service and of its classes, by the name a call gives them, in order
    of that name, each as a call reaches it"""
    result = {}
    for cls in [None, *service["classes"]]:
        for kind, member, definition in members(service, cls):
            result[procedure_of(kind, definition)["procedure"]] = call(
                service_name, cls, kind, member, definition
            )
    return dict(sorted(result.items()))


def _service(info):
    """A service, with its members, and the members of each of its classes, by name"""
    classes = {}
    for cls in sorted(info["classes"], key=lambda x: x["name"]):
        result = {"id": cls["id"]}
        if cls["base"] is not None:
            result["base"] = cls["base"]["service"] + "." + cls["base"]["name"]
        result["documentation"] = cls["documentation"]
        _deprecation(result, cls)
        result["methods"] = _named(cls["methods"], _method)
        result["static_methods"] = _named(cls["static_methods"], _method)
        result["properties"] = _named(cls["properties"], _property)
        classes[cls["name"]] = result
    enumerations = {}
    for enumeration in info["enumerations"]:
        result = {
            "id": enumeration["id"],
            "values": [
                _deprecation(
                    {
                        "name": x["name"],
                        "value": x["value"],
                        "documentation": x["documentation"],
                    },
                    x,
                )
                for x in enumeration["values"]
            ],
        }
        if enumeration["flags"]:
            result["flags"] = True
        result["documentation"] = enumeration["documentation"]
        enumerations[enumeration["name"]] = _deprecation(result, enumeration)
    structs = {}
    for struct in info["structs"]:
        result = {
            "id": struct["id"],
            "fields": [
                _deprecation(
                    {
                        "name": x["name"],
                        "type": _type(x["type"]),
                        "documentation": x["documentation"],
                    },
                    x,
                )
                for x in struct["fields"]
            ],
            "documentation": struct["documentation"],
        }
        structs[struct["name"]] = _deprecation(result, struct)
    exceptions = {}
    for exception in info["exceptions"]:
        result = {"id": exception["id"], "documentation": exception["documentation"]}
        _deprecation(result, exception)
        if exception["mapped_type"]:
            result["mapped_type"] = exception["mapped_type"]
        exceptions[exception["name"]] = result
    result = {
        "id": info["id"],
        "documentation": info["documentation"],
        "procedures": _named(info["procedures"], _method),
        "properties": _named(info["properties"], _property),
        "classes": classes,
        "enumerations": dict(sorted(enumerations.items())),
        "structs": dict(sorted(structs.items())),
        "exceptions": dict(sorted(exceptions.items())),
    }
    return _deprecation(result, info)


def _without_internal_procedures(info):
    def public(methods):
        return {k: v for k, v in methods.items() if not v.get("internal", False)}

    classes = {
        name: {
            **cls,
            "methods": public(cls["methods"]),
            "static_methods": public(cls["static_methods"]),
        }
        for name, cls in info["classes"].items()
    }
    return {**info, "procedures": public(info["procedures"]), "classes": classes}


def _definitions(services_info):
    """A definition record for everything the given services define"""
    for service_name, info in services_info.items():
        for name in info.get("classes", {}):
            yield Definition(
                CLASS, service_name, name, [], _register_class(service_name, name)
            )
        for name, enumeration in info.get("enumerations", {}).items():
            yield Definition(
                ENUMERATION,
                service_name,
                name,
                [],
                _register_enumeration(service_name, name, enumeration),
            )
        for name in info.get("exceptions", {}):
            yield Definition(
                EXCEPTION,
                service_name,
                name,
                [],
                _register_exception(service_name, name),
            )
        for name, struct in info.get("structs", {}).items():
            # A structure is registered after the definitions its field types name, as
            # building its fields resolves those types
            yield Definition(
                STRUCT,
                service_name,
                name,
                [as_protobuf_type(field["type"]) for field in struct["fields"]],
                _register_struct(service_name, name, struct),
            )


def _register_class(service, name):
    def register(types):
        types.class_type(service, name)

    return register


def _register_enumeration(service, name, enumeration):
    # The values keep the names they are declared with, as each language names them its own way
    values = dict(
        (
            value["name"],
            {"value": value["value"], "doc": value["documentation"]},
        )
        for value in enumeration["values"]
    )
    flags = enumeration.get("flags", False)

    def register(types):
        types.enumeration_type(service, name).set_values(values, flags=flags)

    return register


def _register_struct(service, name, struct):
    # The fields keep the names they are declared with, as each language names them its own way
    fields = [(field["name"], field["type"]) for field in struct["fields"]]

    def register(types):
        types.struct_type(service, name).set_fields(
            [
                (field_name, as_type(types, type_info))
                for field_name, type_info in fields
            ]
        )

    return register


def _register_exception(service, name):
    def register(types):
        types.exception_type(service, name)

    return register


def _is_collection(typ):
    return isinstance(typ, (TupleType, ListType, SetType, DictionaryType, StructType))


def _with_contained_collection_types(types):
    """The structural types among the given types, and every one they contain, in the order
    they are reached in"""
    result = []
    seen = set()

    def visit(typ):
        key = typ.protobuf_type.SerializeToString()
        if key in seen:
            return
        seen.add(key)
        result.append(typ)
        for contained in _contained_collection_types(typ):
            visit(contained)

    for typ in types:
        if _is_collection(typ):
            visit(typ)
    return result


def _ordering_dependencies(typ):
    """The types that must precede the given type. A list does not wait on a structure it
    holds, which needs only a forward declaration."""
    if isinstance(typ, ListType) and isinstance(typ.value_type, StructType):
        return []
    return _contained_collection_types(typ)


def _contained_collection_types(typ):
    if isinstance(typ, TupleType):
        contained = typ.value_types
    elif isinstance(typ, StructType):
        contained = typ.field_types
    elif isinstance(typ, (ListType, SetType)):
        contained = [typ.value_type]
    elif isinstance(typ, DictionaryType):
        contained = [typ.key_type, typ.value_type]
    else:
        contained = []
    return [x for x in contained if _is_collection(x)]
