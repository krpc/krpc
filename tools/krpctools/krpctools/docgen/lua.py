from krpc.utils import snake_case

from ..lang.lua import LuaLanguage
from .domain import Domain
from .nodes import (
    Class,
    ClassMethod,
    ClassProperty,
    ClassStaticMethod,
    Enumeration,
    EnumerationValue,
    ExceptionNode,
    Procedure,
    Property,
    Struct,
    StructField,
)


class LuaDomain(Domain[LuaLanguage]):
    name = "lua"
    prettyname = "Lua"
    sphinxname = "lua"
    highlight = "lua"
    codeext = "lua"
    language = LuaLanguage()

    def raised_as(self, exception):
        return (
            "Raised as a :class:`krpc.ServerError` whose ``service`` and ``name`` are ``'%s'`` "
            "and ``'%s'``." % (exception.service_name, exception.name)
        )

    def currentmodule(self, name):
        super().currentmodule(name)
        return ".. currentmodule:: %s" % name

    def type_at_position(self, typ):
        # Lua writes a value that can be null as the type or Types.none
        name = self.type(typ)
        return "%s | Types.none" % name if typ.nullable else name

    def return_type(self, typ):
        # A null result is nil
        if typ is not None and typ.nullable:
            return "%s | nil" % self.type(typ)
        return super().return_type(typ)

    def ref(self, obj):
        name = obj.fullname
        if any(
            isinstance(obj, cls)
            for cls in (
                Procedure,
                Property,
                ClassMethod,
                ClassStaticMethod,
                ClassProperty,
                EnumerationValue,
                StructField,
            )
        ):
            name = name.split(".")
            # The client escapes a member, and names a structure field in plain snake case
            if isinstance(obj, StructField):
                name[-1] = snake_case(name[-1])
            else:
                name[-1] = self.language.parse_name(name[-1])
            name = ".".join(name)
        return self.shorten_ref(name)

    # Lua references stay fully qualified, so a link names the service it leads to
    def shorten_ref(self, name, obj=None):
        return name

    def role(self, obj):
        """The role of a cross-reference to a member or type"""
        if isinstance(obj, (Property, ClassProperty, StructField)):
            return "attr"
        if isinstance(obj, EnumerationValue):
            return "data"
        if isinstance(obj, (Procedure, ClassMethod, ClassStaticMethod)):
            return "meth"
        if isinstance(obj, (Class, Enumeration, Struct, ExceptionNode)):
            return "class"
        raise RuntimeError(str(obj))

    def see_service(self, service):
        return ":mod:`%s`" % service.name

    def method_name(self, name):
        return self.language.parse_name(name)

    @staticmethod
    def paramref(name):
        return Domain.paramref(snake_case(name))
