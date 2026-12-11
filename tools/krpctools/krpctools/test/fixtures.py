"""Builders of service definitions in the form servicedefs writes, the HTTP encoding of
KRPC.Services, for the definitions the tests give inline. Each takes the fields a test sets, and
fills in the rest. A deprecated member is given by its deprecation reason."""


def typ(kind, service="", name="", types=(), nullable=False):
    return {
        "kind": kind,
        "service": service,
        "name": name,
        "service_id": 0,
        "id": 0,
        "nullable": nullable,
        "types": list(types),
    }


def class_type(service, name, nullable=False):
    return typ("class", service, name, nullable=nullable)


def enumeration_type(service, name):
    return typ("enumeration", service, name)


def struct_type(service, name):
    return typ("struct", service, name)


def list_type(value_type):
    return typ("list", types=[value_type])


# A parameter with no default value
NO_DEFAULT = object()


def parameter(name, type_info, default=NO_DEFAULT):
    """A parameter. A default of None is a null default, and one of a string the encoded
    value, in base64"""
    return {
        "name": name,
        "type": type_info,
        "has_default_value": default is not NO_DEFAULT,
        "default_value": default if isinstance(default, str) else "",
        "default_value_is_null": default is None,
    }


def _deprecation(deprecated_reason):
    return {
        "deprecated": deprecated_reason is not None,
        "deprecated_reason": deprecated_reason or "",
    }


def procedure(  # noqa: PLR0913
    name,
    id,
    parameters=(),
    return_type=None,
    procedure_name=None,
    documentation="",
    game_scenes=(),
    required_mods=(),
    deprecated_reason=None,
    internal=False,
    multi_tick=False,
    not_streamable=False,
):
    """A procedure, method or static method. Its procedure name defaults to its name, as
    for a procedure of a service"""
    return {
        "name": name,
        "procedure": procedure_name or name,
        "id": id,
        "parameters": list(parameters),
        "return_type": return_type,
        "game_scenes": list(game_scenes),
        "documentation": documentation,
        **_deprecation(deprecated_reason),
        "internal": internal,
        "multi_tick": multi_tick,
        "not_streamable": not_streamable,
        "required_mods": [{"mods": list(x)} for x in required_mods],
    }


def accessor(
    procedure_name,
    id,
    game_scenes=(),
    required_mods=(),
    deprecated_reason=None,
    multi_tick=False,
    not_streamable=False,
):
    return {
        "procedure": procedure_name,
        "id": id,
        "game_scenes": list(game_scenes),
        **_deprecation(deprecated_reason),
        "multi_tick": multi_tick,
        "not_streamable": not_streamable,
        "required_mods": [{"mods": list(x)} for x in required_mods],
    }


def prop(name, type_info, getter=None, setter=None, documentation=""):
    return {
        "name": name,
        "type": type_info,
        "documentation": documentation,
        "getter": getter,
        "setter": setter,
    }


def cls(
    name,
    id,
    base=None,
    methods=(),
    static_methods=(),
    properties=(),
    documentation="",
    deprecated_reason=None,
):
    """A class. Its base is given as the service and name of the base class"""
    return {
        "name": name,
        "id": id,
        "base": None if base is None else class_type(*base),
        "methods": list(methods),
        "static_methods": list(static_methods),
        "properties": list(properties),
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def value(name, number, documentation="", deprecated_reason=None):
    return {
        "name": name,
        "value": number,
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def enumeration(
    name, id, values=(), flags=False, documentation="", deprecated_reason=None
):
    return {
        "name": name,
        "id": id,
        "values": list(values),
        "flags": flags,
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def field(name, type_info, documentation="", deprecated_reason=None):
    return {
        "name": name,
        "type": type_info,
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def struct(name, id, fields=(), documentation="", deprecated_reason=None):
    return {
        "name": name,
        "id": id,
        "fields": list(fields),
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def exception(name, id, mapped_type="", documentation="", deprecated_reason=None):
    return {
        "name": name,
        "id": id,
        "mapped_type": mapped_type,
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }


def service(
    name,
    id,
    procedures=(),
    properties=(),
    classes=(),
    enumerations=(),
    structs=(),
    exceptions=(),
    documentation="",
    deprecated_reason=None,
):
    return {
        "name": name,
        "id": id,
        "procedures": list(procedures),
        "properties": list(properties),
        "classes": list(classes),
        "enumerations": list(enumerations),
        "structs": list(structs),
        "exceptions": list(exceptions),
        "documentation": documentation,
        **_deprecation(deprecated_reason),
    }
