import copy
import os.path
import re
from typing import Generic, TypeVar

from krpc.docmath import to_latex

from ..lang.language import Language
from .nodes import Service

LanguageT = TypeVar("LanguageT", bound=Language)


class Domain(Generic[LanguageT]):
    language: LanguageT

    def __init__(self, macros):
        self.macros = os.path.basename(macros)
        self.macros_dir = os.path.abspath(os.path.dirname(macros))
        self.module = None
        # The services the documentation is generated from, by name
        self.services = {}

    def currentmodule(self, name) -> str:
        self.module = name
        self.language.module = name
        return ""

    def type(self, typ):
        return self.language.parse_type(typ)

    def type_at_position(self, typ):
        """The type at a position inside a value, as the client declares it. A language
        with no separate spelling for a nullable type names the type itself."""
        return self.type(typ)

    def field_type(self, field):
        """The type a structure field is declared with"""
        return self.type_at_position(field.type)

    def return_type(self, typ):
        return self.type(typ) if typ is None else self.type_at_position(typ)

    def parameter_type(self, typ):
        return self.type_at_position(typ)

    def type_description(self, typ):
        return self.type(typ)

    def value(self, value):
        if not hasattr(self.language, "value_map"):
            return value
        return self.language.value_map.get(value, value)

    def default_value(self, value, typ):
        return self.language.parse_default_value(value, typ)

    def ref(self, obj):
        return self.shorten_ref(obj.fullname, obj)

    def shorten_ref(self, name, obj=None):
        name = name.split(".")
        if name[0] == self.module:
            del name[0]
        return ".".join(name)

    def see(self, obj):
        """A cross-reference to a member, type or service"""
        if isinstance(obj, Service):
            return self.see_service(obj)
        return ":%s:`%s`" % (self.role(obj), self.ref(obj))

    def see_service(self, service):
        """A cross-reference to a service"""
        raise NotImplementedError

    # Whether a property's getter and setter are separate functions in the generated code
    separate_accessors = False

    def see_inherited(self, obj):
        """The cross-references to an inherited member, one for each function it is in the
        generated code, each showing only the name"""
        if (
            self.separate_accessors
            and getattr(obj, "getter", None) is not None
            and getattr(obj, "setter", None) is not None
        ):
            setter = copy.copy(obj)
            setter.getter = None
            return [self.see_short(obj), self.see_short(setter)]
        return [self.see_short(obj)]

    def role(self, obj):
        """The role of a cross-reference to a member or type"""
        raise NotImplementedError

    def see_short(self, obj):
        """A cross-reference to a member that shows only the member's name"""
        target = self.ref(obj)
        # The name alone, without the parameters, whose types can hold a < that would end
        # the title
        name = re.split(r"\.|::", target.partition("(")[0])[-1]
        return ":%s:`%s <%s>`" % (self.role(obj), name, target)

    def hierarchy(self, cls):
        """The lines naming the base class of a class and the classes derived directly from it"""
        lines = []
        if cls.base_class is not None:
            lines.append("| Base class: " + self.see(cls.base_class))
        if cls.derived_classes:
            sees = ", ".join(self.see(derived) for derived in cls.derived_classes)
            lines.append("| Derived classes: " + sees)
        return "\n".join(lines)

    def inherited_members(self, inherited):
        """The section listing the members a class inherits, one bullet per base, nearest first"""
        lines = [
            ".. container:: inherited-members",
            "",
            "   .. rubric:: Inherited Members",
            "",
        ]
        for base, members in inherited:
            sees = ", ".join(
                see for member in members for see in self.see_inherited(member)
            )
            lines.append("   * From %s: %s" % (self.see(base), sees))
        return "\n".join(lines)

    def raised_as(self, exception) -> str | None:
        """A sentence saying what the client raises for an exception, or None"""
        return None

    @staticmethod
    def paramref(name):
        return "*%s*" % name

    def code(self, value):
        return "``%s``" % self.value(value)

    @staticmethod
    def math(value):
        return ":math:`%s`" % to_latex(value)

    @staticmethod
    def unit(value):
        return ":math:`%s`" % to_latex(value, unit=True)
