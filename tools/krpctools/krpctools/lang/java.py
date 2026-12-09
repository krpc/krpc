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

from .language import Language

# The classes the generated code nests: Bound in a class with static methods, and Classes in a
# service. A type of one of these names takes a trailing underscore
GENERATED_TYPE_NAMES = frozenset(["Bound", "Classes"])


def type_name(name):
    """The name of a class, enumeration, structure or exception of a service, with a trailing
    underscore where it is the name of a class the generated code nests"""
    return name + "_" if name in GENERATED_TYPE_NAMES else name


class JavaLanguage(Language):
    keywords = set(
        [
            "abstract",
            "continue",
            "for",
            "new",
            "switch",
            "assert",
            "default",
            "goto",
            "package",
            "synchronized",
            "boolean",
            "do",
            "if",
            "private",
            "this",
            "break",
            "double",
            "implements",
            "protected",
            "throw",
            "byte",
            "else",
            "import",
            "public",
            "throws",
            "case",
            "enum",
            "instanceof",
            "return",
            "transient",
            "catch",
            "extends",
            "int",
            "short",
            "try",
            "char",
            "final",
            "interface",
            "static",
            "void",
            "class",
            "finally",
            "long",
            "strictfp",
            "volatile",
            "const",
            "float",
            "native",
            "super",
            "while",
            # The literals, which are reserved as the keywords are
            "false",
            "null",
            "true",
        ]
    ) | set(
        [
            # The methods of java.lang.Object and of the client's base classes, which a
            # generated method of the same name would override or hide
            "clone",
            "compareTo",
            "equals",
            "finalize",
            "getClass",
            "getObjectId",
            "hashCode",
            "notify",
            "notifyAll",
            "toString",
            "wait",
            # The static method of a class with static methods, which binds them to a
            # connection
            "bind",
            # The packages the generated code names types in, which a variable of the same
            # name would obscure
            "com",
            "java",
            "krpc",
            "org",
        ]
    )

    # The locals of a generated method, and the connection a static method takes
    parameter_reserved = frozenset(["_args", "_data", "connection"])

    tuple_types = [
        "Unit",
        "Pair",
        "Triplet",
        "Quartet",
        "Quintet",
        "Sextet",
        "Septet",
        "Octet",
        "Ennead",
        "Decade",
    ]

    type_map = {
        Type.DOUBLE: "double",
        Type.FLOAT: "float",
        Type.SINT32: "int",
        Type.SINT64: "long",
        Type.UINT32: "int",
        Type.UINT64: "long",
        Type.BOOL: "boolean",
        Type.STRING: "String",
        Type.BYTES: "byte[]",
    }

    type_map_classes = {
        Type.DOUBLE: "Double",
        Type.FLOAT: "Float",
        Type.SINT32: "Integer",
        Type.SINT64: "Long",
        Type.UINT32: "Integer",
        Type.UINT64: "Long",
        Type.BOOL: "Boolean",
        Type.STRING: "String",
        Type.BYTES: "byte[]",
    }

    @classmethod
    def get_tuple_class_name(cls, value_types):
        return cls.tuple_types[len(value_types) - 1]

    # The exceptions the mapped types are thrown as. TimeoutException is checked, so a
    # timeout is thrown as the generated exception
    native_exceptions = {
        "System.InvalidOperationException": "java.lang.IllegalStateException",
        "System.ArgumentException": "java.lang.IllegalArgumentException",
        "System.ArgumentNullException": "java.lang.IllegalArgumentException",
        "System.ArgumentOutOfRangeException": "java.lang.IllegalArgumentException",
        "System.NullReferenceException": "java.lang.NullPointerException",
        "System.Collections.Generic.KeyNotFoundException": "java.util.NoSuchElementException",
        "System.IndexOutOfRangeException": "java.lang.IndexOutOfBoundsException",
        "System.DivideByZeroException": "java.lang.ArithmeticException",
        "System.NotSupportedException": "java.lang.UnsupportedOperationException",
        "System.OverflowException": "java.lang.ArithmeticException",
    }

    def __init__(self, qualified=False):
        """With qualified, a class from java.lang is named in full, so that no name a service
        declares can shadow it in the generated code"""
        super().__init__()
        self.qualified = qualified

    def accessor_name(self, prefix, name):
        """The name of a getter or setter, such as getName, with a trailing underscore where it
        is the name of a method of java.lang.Object"""
        name = prefix + name
        return name + "_" if name in self.keywords else name

    def native_exception(self, mapped_type: str) -> str | None:
        return self.native_exceptions.get(mapped_type)

    def exception_alias(self, service: str, name: str, mapped_type: str) -> str | None:
        alias = super().exception_alias(service, name, mapped_type)
        return alias or self.native_exception(mapped_type)

    def stream_error(self) -> str | None:
        return "krpc.client.StreamException"

    def parse_name(self, name):
        return super().parse_name(lower_camel_case(name))

    def _class_name(self, name):
        if self.qualified and name[0].isupper():
            return "java.lang." + name
        return name

    @staticmethod
    def parse_const_name(name):
        # A const name is upper case and a Java keyword lower case, so the two never collide
        return upper_snake_case(name)

    def parse_enum_value_name(self, name):
        return self.parse_const_name(name)

    @staticmethod
    def qualified_class(service, name):
        """The fully qualified name of a class, enumeration or structure of a service"""
        return "krpc.client.services.%s.%s" % (service, type_name(name))

    def parse_type(self, typ):
        return self._parse_type(typ)

    def _at_position(self, typ):
        """The Java type of a value at a position inside a collection. A collection holds
        its values as objects, so a primitive takes its boxed form there whether the
        position can hold null or not."""
        return self._parse_type(typ, True)

    def _parse_type(self, typ, in_collection=False):
        if typ is None:
            if in_collection:
                raise RuntimeError("void type not allowed in collection type")
            return "void"
        if isinstance(typ, ValueType):
            # A primitive takes its boxed form at a position that can hold null
            if in_collection or typ.nullable:
                return self._class_name(self.type_map_classes[typ.protobuf_type.code])
            return self._class_name(self.type_map[typ.protobuf_type.code])
        if isinstance(typ, StreamType):
            if in_collection or typ.nullable:
                return self._class_name(self.type_map_classes[Type.UINT64])
            return self.type_map[Type.UINT64]
        if isinstance(typ, EventType):
            return "krpc.client.Event"
        if isinstance(typ, CallType):
            return "krpc.client.Procedure"
        if isinstance(typ, MessageType):
            return "krpc.schema.KRPC.%s" % typ.message_type.__name__
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return self.qualified_class(
                typ.protobuf_type.service, typ.protobuf_type.name
            )
        if isinstance(typ, TupleType):
            name = self.get_tuple_class_name(typ.value_types)
            return (
                "org.javatuples."
                + name
                + "<%s>" % (",".join(self._at_position(t) for t in typ.value_types))
            )
        if isinstance(typ, ListType):
            return "java.util.List<%s>" % self._at_position(typ.value_type)
        if isinstance(typ, SetType):
            return "java.util.Set<%s>" % self._at_position(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "java.util.Map<%s,%s>" % (
                self._at_position(typ.key_type),
                self._at_position(typ.value_type),
            )
        raise RuntimeError("Unknown type '%s'" % str(typ))
