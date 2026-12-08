from collections import OrderedDict, defaultdict

from ..definitions import call, calls, members, procedure_of
from ..utils import as_type, decode_default_value


def without_id(info):
    """A definition without its id, which the docs leave out"""
    return {key: value for key, value in info.items() if key != "id"}


class Appendable:
    # The base class that declares a class member, and its member there, set by
    # link_class_bases for a member a class inherits
    inherited_from = None
    inherited_member = None

    def __init__(self):
        self._appended = []

    def append(self, value):
        self._appended.append(value)

    def clear_appended(self):
        self._appended = []

    @property
    def appended(self):
        return "\n\n".join(self._appended)


def _service_required_mods(procedures):
    """The mods every procedure of a service requires, the Available property aside, or None"""
    requirements = [
        info.get("required_mods")
        for pname, info in procedures.items()
        if pname != "get_Available"
    ]
    if (
        requirements
        and requirements[0]
        and all(x == requirements[0] for x in requirements)
    ):
        return requirements[0]
    return None


def _required_mods(requirement):
    """The text of a mod requirement, each mod a substitution that links it"""
    return " or ".join(
        " and ".join("|mod %s|" % mod for mod in mods) for mods in requirement
    )


class Service(Appendable):
    def __init__(  # noqa: PLR0913
        self,
        name,
        procedures,
        properties,
        classes,
        enumerations,
        exceptions,
        documentation,
        sort,
        types,
        structs=None,
        deprecated=False,
        deprecated_reason="",
    ):
        super().__init__()
        self.types = types
        self.name = name
        self.fullname = name
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "T:%s" % name

        service = {
            "procedures": procedures,
            "properties": properties,
            "classes": classes,
        }
        # A mod service's page describes its mod, so its members leave the mod out
        service_mods = _service_required_mods(calls(name, service))

        def procedures_of(cls):
            """Each procedure of the service or a class, as its kind, member name, the name a
            call gives it, and the arguments of its node"""
            for kind, member, definition in members(service, cls):
                info = without_id(call(name, cls, kind, member, definition))
                for key in ("kind", "class", "member"):
                    del info[key]
                if "required_mods" in info:
                    requirement = info.pop("required_mods")
                    if requirement != service_mods:
                        info["required_mods"] = _required_mods(requirement)
                if "game_scenes" in info:
                    info["game_scenes"] = ", ".join(
                        x.replace("_", " ").title() for x in info["game_scenes"]
                    )
                else:
                    info["game_scenes"] = "All"
                yield kind, member, procedure_of(kind, definition)["procedure"], info

        service_members = []
        accessors = defaultdict(dict)
        for kind, member, pname, info in procedures_of(None):
            procedure = Procedure(name, pname, types=types, **info)
            if kind == "procedure":
                service_members.append(procedure)
            else:
                accessors[member][kind] = procedure
        for propname, prop in accessors.items():
            service_members.append(Property(name, propname, **prop))

        self.classes = {
            cname: Class(
                name,
                cname,
                list(procedures_of(cname)),
                documentation=cinfo["documentation"],
                sort=sort,
                types=types,
                deprecated=cinfo.get("deprecated", False),
                deprecated_reason=cinfo.get("deprecated_reason", ""),
                base=cinfo.get("base", ""),
            )
            for (cname, cinfo) in classes.items()
        }
        self.enumerations = {
            ename: Enumeration(name, ename, sort=sort, **without_id(einfo))
            for (ename, einfo) in enumerations.items()
        }
        self.structs = {
            sname: Struct(name, sname, types=types, **without_id(sinfo))
            for (sname, sinfo) in (structs or {}).items()
        }
        self.exceptions = {
            ename: ExceptionNode(name, ename, **without_id(einfo))
            for (ename, einfo) in exceptions.items()
        }

        self.members = OrderedDict(
            (member.name, member) for member in sorted(service_members, key=sort)
        )

    def remove(self, member_name):
        if member_name in self.classes:
            del self.classes[member_name]
        if member_name in self.enumerations:
            del self.enumerations[member_name]
        if member_name in self.structs:
            del self.structs[member_name]
        if member_name in self.exceptions:
            del self.exceptions[member_name]
        del self.members[member_name]


class Class(Appendable):
    def __init__(
        self,
        service_name,
        name,
        procedures,
        documentation,
        sort,
        types,
        deprecated=False,
        deprecated_reason="",
        base="",
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        self.base = base
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "T:%s.%s" % (service_name, name)

        members = []
        properties = defaultdict(dict)

        for kind, member, pname, pinfo in procedures:
            if kind == "method":
                members.append(
                    ClassMethod(service_name, name, member, pname, types=types, **pinfo)
                )
            elif kind == "static_method":
                members.append(
                    ClassStaticMethod(
                        service_name, name, member, pname, types=types, **pinfo
                    )
                )
            else:
                proc = Procedure(service_name, pname, types=types, **pinfo)
                properties[member][kind] = proc

        for propname, prop in properties.items():
            members.append(ClassProperty(service_name, name, propname, **prop))

        self.members = OrderedDict(
            (member.name, member) for member in sorted(members, key=sort)
        )
        # Set by link_class_bases
        self.own_members = self.members
        self.inherited = []
        self.derived_classes = []
        self.inherited_members = []
        self.base_class = None


def link_class_bases(services):
    """Split each class's members into those it declares and those it inherits. A base the
    services do not hold ends the chain."""

    def ancestors(cls):
        start = cls
        seen = set()
        while cls.base:
            if cls.base in seen:
                raise RuntimeError(
                    "The base classes of %s.%s form a cycle"
                    % (start.service_name, start.name)
                )
            seen.add(cls.base)
            service, _, name = cls.base.partition(".")
            if service not in services or name not in services[service].classes:
                return
            cls = services[service].classes[name]
            yield cls

    def instance_members(cls, own=False):
        members = cls.own_members if own else cls.members
        return [m for m in members.values() if m.member_type != "class_static_method"]

    classes = [cls for service in services.values() for cls in service.classes.values()]
    bases = {id(cls): list(ancestors(cls)) for cls in classes}
    for cls in classes:
        names = {m.name for base in bases[id(cls)] for m in instance_members(base)}
        cls.inherited_members = [m for m in instance_members(cls) if m.name in names]
        inherited = set(map(id, cls.inherited_members))
        cls.own_members = OrderedDict(
            (name, m) for name, m in cls.members.items() if id(m) not in inherited
        )
    for cls in classes:
        cls.base_class = next(iter(bases[id(cls)]), None)
        for member in cls.inherited_members:
            member.inherited_from = next(
                base for base in bases[id(cls)] if member.name in base.own_members
            )
            member.inherited_member = member.inherited_from.own_members[member.name]
        if cls.base_class is not None:
            cls.base_class.derived_classes.append(cls)
        # A base with no instance members of its own has nothing to list
        cls.inherited = [
            (base, members)
            for base in bases[id(cls)]
            if (members := instance_members(base, own=True))
        ]
    for cls in classes:
        cls.derived_classes.sort(key=lambda x: (x.service_name, x.name))


_NO_DEFAULT_VALUE = object()


class Parameter(Appendable):
    def __init__(
        self,
        name,
        type,
        documentation,
        types,
        procedure,
        default_value=_NO_DEFAULT_VALUE,
    ):
        super().__init__()
        self.types = types
        self.name = name
        self.type = as_type(self.types, type)
        # A default value of None is a null default
        self.has_default_value = default_value is not _NO_DEFAULT_VALUE
        if self.has_default_value:
            location = "%s parameter %s" % (procedure, name)
            default_value = decode_default_value(default_value, self.type, location)
        else:
            default_value = None
        self.default_value = default_value
        self.documentation = documentation


MULTI_TICK = "May take more than one game update to complete."
NOT_STREAMABLE = "No"


def _property_note(getter, setter, flag, note, getting_note, setting_note):
    """The note of a property for a flag of its accessors, or None if neither has it. When
    only one of two accessors has it, the note names that accessor."""
    gets = getter is not None and getattr(getter, flag)
    sets = setter is not None and getattr(setter, flag)
    if getter is not None and setter is not None and gets != sets:
        return getting_note if gets else setting_note
    return note if gets or sets else None


def _property_multi_tick(getter, setter):
    return _property_note(
        getter,
        setter,
        "is_multi_tick",
        MULTI_TICK,
        "Getting it may take more than one game update to complete.",
        "Setting it may take more than one game update to complete.",
    )


def _property_not_streamable(getter, setter):
    return _property_note(
        getter,
        setter,
        "is_not_streamable",
        NOT_STREAMABLE,
        "Not when getting it",
        "Not when setting it",
    )


def _property_game_scenes(getter, setter):
    """The game scenes of a property, naming the accessor when the two differ"""
    if getter is None:
        return setter.game_scenes
    if setter is None or setter.game_scenes == getter.game_scenes:
        return getter.game_scenes
    return "%s (getter); %s (setter)" % (getter.game_scenes, setter.game_scenes)


class Procedure(Appendable):
    member_type = "procedure"

    def __init__(  # noqa: PLR0913
        self,
        service_name,
        name,
        parameters,
        documentation,
        types,
        return_type=None,
        game_scenes=None,
        deprecated=False,
        deprecated_reason="",
        multi_tick=False,
        required_mods=None,
        not_streamable=False,
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        if return_type is not None:
            self.return_type = as_type(self.types, return_type)
        else:
            self.return_type = None
        self.parameters = [
            Parameter(
                documentation=documentation,
                types=types,
                procedure=self.fullname,
                **info,
            )
            for info in parameters
        ]
        self.game_scenes = game_scenes
        self.is_multi_tick = multi_tick
        self.required_mods = required_mods
        self.multi_tick = MULTI_TICK if multi_tick else None
        self.is_not_streamable = not_streamable
        self.not_streamable = NOT_STREAMABLE if not_streamable else None
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "M:%s.%s" % (service_name, name)


class Property(Appendable):
    member_type = "property"

    def __init__(self, service_name, name, getter=None, setter=None):
        super().__init__()
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        if getter is not None:
            self.type = getter.return_type
            self.required_mods = getter.required_mods
            self.documentation = getter.documentation
            self.deprecated = getter.deprecated
            self.deprecated_reason = getter.deprecated_reason
        else:
            assert setter is not None
            self.type = setter.parameters[0].type
            self.required_mods = setter.required_mods
            self.documentation = setter.documentation
            self.deprecated = setter.deprecated
            self.deprecated_reason = setter.deprecated_reason
        self.getter = getter
        self.setter = setter
        self.game_scenes = _property_game_scenes(getter, setter)
        self.multi_tick = _property_multi_tick(getter, setter)
        self.not_streamable = _property_not_streamable(getter, setter)
        self.cref = "M:%s.%s" % (service_name, name)


class ClassMethod(Appendable):
    member_type = "class_method"

    def __init__(  # noqa: PLR0913
        self,
        service_name,
        class_name,
        name,
        procedure_name,
        parameters,
        documentation,
        types,
        return_type=None,
        game_scenes=None,
        deprecated=False,
        deprecated_reason="",
        multi_tick=False,
        required_mods=None,
        not_streamable=False,
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.class_name = class_name
        self.name = name
        # The name a call gives the method's procedure
        self.procedure_name = procedure_name
        self.fullname = service_name + "." + class_name + "." + name
        if return_type is not None:
            self.return_type = as_type(self.types, return_type)
        else:
            self.return_type = None
        self.parameters = [
            Parameter(
                documentation=documentation,
                types=types,
                procedure=self.fullname,
                **info,
            )
            for info in parameters
        ]
        self.game_scenes = game_scenes
        self.is_multi_tick = multi_tick
        self.required_mods = required_mods
        self.multi_tick = MULTI_TICK if multi_tick else None
        self.is_not_streamable = not_streamable
        self.not_streamable = NOT_STREAMABLE if not_streamable else None
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "M:%s.%s.%s" % (service_name, class_name, name)


class ClassStaticMethod(Appendable):
    member_type = "class_static_method"

    def __init__(  # noqa: PLR0913
        self,
        service_name,
        class_name,
        name,
        procedure_name,
        parameters,
        documentation,
        types,
        return_type=None,
        game_scenes=None,
        deprecated=False,
        deprecated_reason="",
        multi_tick=False,
        required_mods=None,
        not_streamable=False,
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.class_name = class_name
        self.name = name
        # The name a call gives the method's procedure
        self.procedure_name = procedure_name
        self.fullname = service_name + "." + class_name + "." + name
        if return_type is not None:
            self.return_type = as_type(self.types, return_type)
        else:
            self.return_type = None
        self.parameters = [
            Parameter(
                documentation=documentation,
                types=types,
                procedure=self.fullname,
                **info,
            )
            for info in parameters
        ]
        self.game_scenes = game_scenes
        self.is_multi_tick = multi_tick
        self.required_mods = required_mods
        self.multi_tick = MULTI_TICK if multi_tick else None
        self.is_not_streamable = not_streamable
        self.not_streamable = NOT_STREAMABLE if not_streamable else None
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "M:%s.%s.%s" % (service_name, class_name, name)


class ClassProperty(Appendable):
    member_type = "class_property"

    def __init__(self, service_name, class_name, name, getter=None, setter=None):
        super().__init__()
        self.service_name = service_name
        self.class_name = class_name
        if getter is not None:
            self.type = getter.return_type
            self.required_mods = getter.required_mods
            self.documentation = getter.documentation
            self.deprecated = getter.deprecated
            self.deprecated_reason = getter.deprecated_reason
        else:
            assert setter is not None
            self.type = setter.parameters[1].type
            self.required_mods = setter.required_mods
            self.documentation = setter.documentation
            self.deprecated = setter.deprecated
            self.deprecated_reason = setter.deprecated_reason
        self.name = name
        self.fullname = service_name + "." + class_name + "." + name
        self.getter = getter
        self.setter = setter
        self.game_scenes = _property_game_scenes(getter, setter)
        self.multi_tick = _property_multi_tick(getter, setter)
        self.not_streamable = _property_not_streamable(getter, setter)
        self.cref = "M:%s.%s.%s" % (service_name, class_name, name)


class Enumeration(Appendable):
    def __init__(
        self,
        service_name,
        name,
        values,
        documentation,
        sort,
        deprecated=False,
        deprecated_reason="",
        flags=False,
    ):
        super().__init__()
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        self.flags = flags
        values = (EnumerationValue(service_name, name, **value) for value in values)
        self.values = OrderedDict((v.name, v) for v in sorted(values, key=sort))
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "T:%s.%s" % (service_name, name)


class EnumerationValue(Appendable):
    def __init__(
        self,
        service_name,
        enum_name,
        name,
        value,
        documentation,
        deprecated=False,
        deprecated_reason="",
    ):
        super().__init__()
        self.service_name = service_name
        self.enum_name = enum_name
        self.name = name
        self.fullname = service_name + "." + enum_name + "." + name
        self.value = value
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "M:%s.%s.%s" % (service_name, enum_name, name)


class Struct(Appendable):
    def __init__(
        self,
        service_name,
        name,
        fields,
        documentation,
        types,
        deprecated=False,
        deprecated_reason="",
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        # The fields keep the order the structure declares them in, which is the order their
        # values are encoded in, rather than being sorted like the members of a class
        self.fields = OrderedDict(
            (field["name"], StructField(service_name, name, types=types, **field))
            for field in fields
        )
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "T:%s.%s" % (service_name, name)


class StructField(Appendable):
    def __init__(
        self,
        service_name,
        struct_name,
        name,
        type,
        documentation,
        types,
        deprecated=False,
        deprecated_reason="",
    ):
        super().__init__()
        self.types = types
        self.service_name = service_name
        self.struct_name = struct_name
        self.name = name
        self.fullname = service_name + "." + struct_name + "." + name
        self.type = as_type(self.types, type)
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.cref = "M:%s.%s.%s" % (service_name, struct_name, name)


class ExceptionNode(Appendable):
    def __init__(
        self,
        service_name,
        name,
        documentation,
        deprecated=False,
        deprecated_reason="",
        mapped_type="",
    ):
        super().__init__()
        self.service_name = service_name
        self.name = name
        self.fullname = service_name + "." + name
        self.documentation = documentation
        self.deprecated = deprecated
        self.deprecated_reason = deprecated_reason
        self.mapped_type = mapped_type
        self.cref = "T:%s.%s" % (service_name, name)
