from krpc.schema.KRPC_pb2 import Type
from krpc.types import (
    CallType,
    ClassType,
    DictionaryType,
    EnumerationType,
    EventType,
    ListType,
    MessageType,
    SetType,
    StreamType,
    StructType,
    TupleType,
    ValueType,
)
from krpc.utils import snake_case

from ..lang.cpp import CppLanguage, type_name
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
    Service,
    Struct,
    StructField,
)


class CppDomain(Domain[CppLanguage]):
    separate_accessors = True

    name = "cpp"
    prettyname = "C++"
    sphinxname = "cpp"
    highlight = "cpp"
    codeext = "cpp"
    language = CppLanguage()

    def raised_as(self, exception):
        alias = self.language.exception_alias(
            exception.service_name, exception.name, exception.mapped_type
        )
        if alias == self.language.stream_error():
            return "An alias of :class:`krpc::StreamError`."
        if alias is not None:
            return "An alias of ``%s``." % alias
        return "A subclass of :class:`krpc::ServerError`."

    def currentmodule(self, name):
        super().currentmodule(name)
        return ".. namespace:: krpc::services::%s" % name

    def method_name(self, name):
        """The C++ name of a member. A name that is a keyword is suffixed with an
        underscore, as the client generator does, and the suffix is added after the
        name is converted so that the two agree."""
        return self.language.parse_name(name)

    def enumeration_name(self, name):
        return self.language.parse_name(name)

    def type(self, typ):
        if isinstance(typ, StreamType):
            return self.language.type_map[Type.UINT64]
        if isinstance(typ, EventType):
            return "krpc::Event"
        if isinstance(typ, CallType):
            return "krpc::Procedure"
        return super().type(typ)

    def type_description(self, typ):
        if typ is None:
            return "void"
        if isinstance(typ, ValueType):
            return self.language.type_map[typ.protobuf_type.code]
        if isinstance(typ, StreamType):
            return self.language.type_map[Type.UINT64]
        if isinstance(typ, (EventType, CallType)):
            return ":class:`%s`" % self.type(typ)
        if isinstance(typ, MessageType):
            return ":class:`krpc::schema::%s`" % typ.python_type.__name__
        if isinstance(typ, ClassType):
            return ":class:`%s`" % self.type(typ)
        if isinstance(typ, EnumerationType):
            return ":class:`%s`" % self.type(typ)
        if isinstance(typ, StructType):
            return ":class:`%s`" % self.type(typ)
        if isinstance(typ, ListType):
            return "std::vector<%s>" % self.type_description(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "std::map<%s, %s>" % (
                self.type_description(typ.key_type),
                self.type_description(typ.value_type),
            )
        if isinstance(typ, SetType):
            return "std::set<%s>" % self.type_description(typ.value_type)
        if isinstance(typ, TupleType):
            return "std::tuple<%s>" % ", ".join(
                self.type_description(typ) for typ in typ.value_types
            )
        raise RuntimeError("Unknown type '%s'" % str(typ))

    @staticmethod
    def type_name(obj):
        """The name of a class, enumeration, structure or exception in the generated code"""
        return type_name(obj.name)

    def ref(self, obj):
        name = obj.fullname.split(".")
        # A type, and a member of one, is named as the generated code names the type
        if not isinstance(obj, (Service, Procedure, Property)):
            name[1] = type_name(name[1])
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
            name[-1] = self.method_name(name[-1])
        if isinstance(obj, (Property, ClassProperty)) and obj.getter is None:
            name[-1] = "set_" + name[-1]
        return self.shorten_ref(".".join(name)).replace(".", "::")

    def role(self, obj):
        """The role of a cross-reference to a member or type"""
        if isinstance(
            obj, (Property, ClassProperty, Procedure, ClassMethod, ClassStaticMethod)
        ):
            return "func"
        if isinstance(obj, (Class, ExceptionNode)):
            return "class"
        if isinstance(obj, Enumeration):
            return "enum"
        if isinstance(obj, EnumerationValue):
            return "enumerator"
        if isinstance(obj, Struct):
            return "struct"
        if isinstance(obj, StructField):
            return "member"
        raise RuntimeError(str(obj))

    def see_service(self, service):
        return ":class:`%s`" % service.name

    @staticmethod
    def paramref(name):
        return Domain.paramref(snake_case(name))
