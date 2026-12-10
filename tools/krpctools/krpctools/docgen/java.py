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
from krpc.utils import lower_camel_case, upper_snake_case

from ..lang.java import JavaLanguage, type_name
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


class JavaDomain(Domain[JavaLanguage]):
    separate_accessors = True

    name = "java"
    prettyname = "Java"
    sphinxname = "java"
    highlight = "java"
    codeext = "java"
    language = JavaLanguage()

    def raised_as(self, exception):
        alias = self.language.exception_alias(
            exception.service_name, exception.name, exception.mapped_type
        )
        if alias is not None:
            return (
                "The client throws :type:`%s` for this exception, and has no class for it."
                % (alias)
            )
        return "A subclass of :type:`krpc.client.ServerException`."

    def currentmodule(self, name):
        super().currentmodule(name)
        return ".. package:: krpc.client.services.%s" % name

    def method_name(self, name):
        if lower_camel_case(name) in self.language.keywords:
            return "%s_" % name
        return name

    def accessor_name(self, prefix, name):
        return self.language.accessor_name(prefix, name)

    def parameter_name(self, name):
        """The name of a constructor parameter of a structure field, as the code names it"""
        return self.language.parse_name(name)

    def type(self, typ):
        return self._type(typ)

    def type_at_position(self, typ):
        # A primitive takes its boxed form at a position that can hold null, which is the
        # same form it takes inside a collection
        return self._type(typ, generic=typ.nullable)

    def _type(self, typ, generic=False):
        if typ is None:
            return "void"
        if not generic and isinstance(typ, ValueType):
            return self.language.type_map[typ.protobuf_type.code]
        if generic and isinstance(typ, ValueType):
            return self.language.type_map_classes[typ.protobuf_type.code]
        if isinstance(typ, StreamType):
            if generic:
                return self.language.type_map_classes[Type.UINT64]
            return self.language.type_map[Type.UINT64]
        if isinstance(typ, EventType):
            return "krpc.client.Event"
        if isinstance(typ, CallType):
            return "krpc.client.Procedure"
        if isinstance(typ, MessageType):
            return "krpc.schema.KRPC.%s" % typ.message_type.__name__
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return self.shorten_ref(
                "%s.%s" % (typ.protobuf_type.service, type_name(typ.protobuf_type.name))
            )
        if isinstance(typ, ListType):
            return "java.util.List<%s>" % self._type(typ.value_type, True)
        if isinstance(typ, DictionaryType):
            return "java.util.Map<%s,%s>" % (
                self._type(typ.key_type, True),
                self._type(typ.value_type, True),
            )
        if isinstance(typ, SetType):
            return "java.util.Set<%s>" % self._type(typ.value_type, True)
        if isinstance(typ, TupleType):
            name = self.language.tuple_types[len(typ.value_types) - 1]
            return "org.javatuples.%s<%s>" % (
                name,
                ",".join(self._type(typ, True) for typ in typ.value_types),
            )
        raise RuntimeError("Unknown type '%s'" % str(typ))

    def type_description(self, typ):
        if isinstance(typ, (ValueType, StreamType)):
            return self._type(typ)
        if isinstance(typ, (MessageType, EventType)):
            return ":type:`%s`" % self._type(typ)
        if isinstance(typ, ClassType):
            return ":type:`%s`" % self.type(typ)
        if isinstance(typ, EnumerationType):
            return ":class:`%s`" % self.type(typ)
        if isinstance(typ, StructType):
            return ":type:`%s`" % self.type(typ)
        if isinstance(typ, ListType):
            return ":class:`java.util.List<%s>`" % self._type(typ.value_type, True)
        if isinstance(typ, DictionaryType):
            return ":class:`java.util.Map<%s,%s>`" % (
                self._type(typ.key_type, True),
                self._type(typ.value_type, True),
            )
        if isinstance(typ, SetType):
            return ":class:`java.util.Set<%s>`" % self._type(typ.value_type, True)
        if isinstance(typ, TupleType):
            name = self.language.tuple_types[len(typ.value_types) - 1]
            return ":class:`org.javatuples.%s<%s>`" % (
                name,
                ",".join(self._type(typ, True) for typ in typ.value_types),
            )
        raise RuntimeError("Unknown type '%s'" % str(typ))

    @staticmethod
    def type_name(obj):
        """The name of a class, enumeration, structure or exception in the generated code"""
        return type_name(obj.name)

    def ref(self, obj):
        name = obj.fullname
        # A type, and a member of one, is named as the generated code names the type
        if not isinstance(obj, (Service, Procedure, Property)):
            parts = name.split(".")
            parts[1] = type_name(parts[1])
            name = ".".join(parts)
        # A service's procedures and properties are members of the class named after the service
        if isinstance(obj, (Procedure, Property)):
            name = obj.service_name + "." + name
        if isinstance(obj, (Procedure, ClassMethod, ClassStaticMethod)):
            parameters = [self.type(p.type) for p in obj.parameters]
            if isinstance(obj, ClassMethod):
                parameters = parameters[1:]
            name = name.split(".")
            method = lower_camel_case(name[-1])
            if method in self.language.keywords:
                method += "_"
            name[-1] = method + "(" + ", ".join(parameters) + ")"
            name = ".".join(name)
        elif isinstance(obj, (Property, ClassProperty)):
            name = name.split(".")
            if obj.getter is not None:
                name[-1] = self.language.accessor_name("get", name[-1]) + "()"
            else:
                name[-1] = "%s(%s)" % (
                    self.language.accessor_name("set", name[-1]),
                    self.type(obj.type),
                )
            name = ".".join(name)
        elif isinstance(obj, EnumerationValue):
            name = name.split(".")
            name[-1] = upper_snake_case(name[-1])
            name = ".".join(name)
        elif isinstance(obj, StructField):
            name = name.split(".")
            name[-1] = self.language.accessor_name("get", name[-1]) + "()"
            name = ".".join(name)
        return self.shorten_ref(name)

    def role(self, obj):
        """The role of a cross-reference to a member or type"""
        if any(
            isinstance(obj, cls)
            for cls in (
                Procedure,
                ClassMethod,
                ClassStaticMethod,
                Property,
                ClassProperty,
                StructField,
            )
        ):
            return "meth"
        if isinstance(obj, EnumerationValue):
            return "field"
        if any(
            isinstance(obj, cls) for cls in (Class, Enumeration, Struct, ExceptionNode)
        ):
            return "type"
        raise RuntimeError(str(obj))

    def see_service(self, service):
        return ":type:`%s`" % service.name
