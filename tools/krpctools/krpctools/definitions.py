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
    members by name, and each procedure records its kind, class and member, from the group
    the tree puts it in.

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


def _procedure(info, documentation, kind, cls, member, parameters, return_type):
    """A procedure, of the kind a member of the given class, or of the service for none"""
    result = {
        "id": info["id"],
        "kind": kind,
        "class": cls,
        "member": member,
        "parameters": parameters,
    }
    if return_type is not None:
        result["return_type"] = _type(return_type)
    if info["game_scenes"]:
        result["game_scenes"] = [x.upper() for x in info["game_scenes"]]
    if info["required_mods"]:
        result["required_mods"] = [x["mods"] for x in info["required_mods"]]
    result["documentation"] = documentation
    _deprecation(result, info)
    if info.get("internal"):
        result["internal"] = True
    if info["multi_tick"]:
        result["multi_tick"] = True
    return result


def _members(procedures, service, cls, info):
    """Add the procedures of the methods, static methods and properties of a service, or of
    one of its classes"""
    if cls is None:
        instance = []
        kinds = [("procedure", "procedures")]
    else:
        this = {"code": "CLASS", "service": service, "name": cls}
        instance = [{"name": "this", "type": this}]
        kinds = [("method", "methods"), ("static_method", "static_methods")]
    for kind, key in kinds:
        for method in info[key]:
            parameters = [_parameter(x) for x in method["parameters"]]
            if kind == "method":
                parameters = instance + parameters
            procedures[method["procedure"]] = _procedure(
                method,
                method["documentation"],
                kind,
                cls,
                method["name"],
                parameters,
                method["return_type"],
            )
    for prop in info["properties"]:
        if prop["getter"] is not None:
            procedures[prop["getter"]["procedure"]] = _procedure(
                prop["getter"],
                prop["documentation"],
                "getter",
                cls,
                prop["name"],
                list(instance),
                prop["type"],
            )
        if prop["setter"] is not None:
            value = {"name": "value", "type": _type(prop["type"])}
            procedures[prop["setter"]["procedure"]] = _procedure(
                prop["setter"],
                prop["documentation"],
                "setter",
                cls,
                prop["name"],
                instance + [value],
                None,
            )


def _service(info):
    """A service, with its members by name, and its procedures by the name a call gives"""
    name = info["name"]
    procedures = {}
    _members(procedures, name, None, info)
    classes = {}
    for cls in info["classes"]:
        _members(procedures, name, cls["name"], cls)
        result = {"id": cls["id"]}
        if cls["base"] is not None:
            result["base"] = cls["base"]["service"] + "." + cls["base"]["name"]
        result["documentation"] = cls["documentation"]
        classes[cls["name"]] = _deprecation(result, cls)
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
        "procedures": dict(sorted(procedures.items())),
        "classes": dict(sorted(classes.items())),
        "enumerations": dict(sorted(enumerations.items())),
        "structs": dict(sorted(structs.items())),
        "exceptions": dict(sorted(exceptions.items())),
    }
    return _deprecation(result, info)


def _without_internal_procedures(info):
    procedures = info.get("procedures", {})
    return {
        **info,
        "procedures": {
            name: procedure
            for name, procedure in procedures.items()
            if not procedure.get("internal", False)
        },
    }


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
