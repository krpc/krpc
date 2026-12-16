from krpc.schema.KRPC_pb2 import Type
from krpc.types import (
    CallType,
    ClassType,
    DictionaryType,
    EnumerationType,
    EventType,
    ListType,
    SetType,
    StructType,
    TupleType,
    ValueType,
)

from .language import Language, float32_literal

# The .NET exception each mapped type is thrown as
_NATIVE_EXCEPTIONS = {
    "System.InvalidOperationException": "global::System.InvalidOperationException",
    "System.ArgumentException": "global::System.ArgumentException",
    "System.ArgumentNullException": "global::System.ArgumentNullException",
    "System.ArgumentOutOfRangeException": "global::System.ArgumentOutOfRangeException",
    "System.NullReferenceException": "global::System.NullReferenceException",
    "System.Collections.Generic.KeyNotFoundException": (
        "global::System.Collections.Generic.KeyNotFoundException"
    ),
    "System.IndexOutOfRangeException": "global::System.IndexOutOfRangeException",
    "System.DivideByZeroException": "global::System.DivideByZeroException",
    "System.NotSupportedException": "global::System.NotSupportedException",
    "System.TimeoutException": "global::System.TimeoutException",
    "System.OverflowException": "global::System.OverflowException",
}

# The native exceptions that are sealed, which the client throws with no class of its own
_SEALED_EXCEPTIONS = {"global::System.IndexOutOfRangeException"}

# The exceptions whose constructors take the parameter name before the message
_PARAMETER_NAME_FIRST = {
    "global::System.ArgumentNullException",
    "global::System.ArgumentOutOfRangeException",
}


# The members of a connection callable with no arguments, which a call of the extension method of
# a service of the same name would call instead. A test in the client checks the list
CONNECTION_MEMBERS = frozenset(
    ["ConnectLocal", "Dispose", "GetHashCode", "GetType", "ToString"]
)

# The classes generated in the namespace of each service, beside its types, and the class a class
# with static methods nests
GENERATED_TYPE_NAMES = frozenset(["Bound", "ExtensionMethods", "Service"])


def service_accessor(name):
    """The name of the extension method that reaches a service, with a trailing underscore
    where a member of the connection would be called in its place, or where it is the name of
    the class that holds it"""
    if name in CONNECTION_MEMBERS or name == "ExtensionMethods":
        return name + "_"
    return name


def type_name(name):
    """The name of a class, enumeration, structure or exception of a service, with a trailing
    underscore where it is the name of a class generated beside it"""
    return name + "_" if name in GENERATED_TYPE_NAMES else name


class CsharpLanguage(Language):
    keywords = set(
        [
            "abstract",
            "as",
            "base",
            "bool",
            "break",
            "byte",
            "case",
            "catch",
            "char",
            "checked",
            "class",
            "const",
            "continue",
            "decimal",
            "default",
            "delegate",
            "do",
            "double",
            "else",
            "enum",
            "event",
            "explicit",
            "extern",
            "false",
            "finally",
            "fixed",
            "float",
            "for",
            "foreach",
            "goto",
            "if",
            "implicit",
            "in",
            "int",
            "interface",
            "internal",
            "is",
            "lock",
            "long",
            "namespace",
            "new",
            "null",
            "object",
            "operator",
            "out",
            "override",
            "params",
            "private",
            "protected",
            "public",
            "readonly",
            "ref",
            "return",
            "sbyte",
            "sealed",
            "short",
            "sizeof",
            "stackalloc",
            "static",
            "string",
            "struct",
            "switch",
            "this",
            "throw",
            "true",
            "try",
            "typeof",
            "uint",
            "ulong",
            "unchecked",
            "unsafe",
            "ushort",
            "using",
            "virtual",
            "void",
            "volatile",
            "while",
        ]
    ) | set(
        [
            # The members of object, of the client's base classes and of a generated
            # structure or service, which a generated member of the same name would hide
            "AddExceptionTypes",
            # The static method and nested class of a class with static methods
            "Bind",
            "Bound",
            "CompareTo",
            "Equals",
            "Finalize",
            "GetHashCode",
            "GetObjectId",
            "GetType",
            "MemberwiseClone",
            "ReferenceEquals",
            "ToString",
        ]
    )

    # The locals of a generated method, the connection a static method takes, and the
    # operator its null check uses
    parameter_reserved = frozenset(["_args", "_result", "connection", "nameof"])

    type_map = {
        Type.DOUBLE: "double",
        Type.FLOAT: "float",
        Type.SINT32: "int",
        Type.SINT64: "long",
        Type.UINT32: "uint",
        Type.UINT64: "ulong",
        Type.BOOL: "bool",
        Type.STRING: "string",
        Type.BYTES: "byte[]",
    }

    # The named constants are already of the type they belong to, so the "f" suffix that a
    # FLOAT literal needs must not be appended to them.
    special_values = {
        (Type.DOUBLE, "nan"): "double.NaN",
        (Type.DOUBLE, "inf"): "double.PositiveInfinity",
        (Type.DOUBLE, "-inf"): "double.NegativeInfinity",
        (Type.DOUBLE, "max"): "double.MaxValue",
        (Type.DOUBLE, "lowest"): "double.MinValue",
        (Type.FLOAT, "nan"): "float.NaN",
        (Type.FLOAT, "inf"): "float.PositiveInfinity",
        (Type.FLOAT, "-inf"): "float.NegativeInfinity",
        (Type.FLOAT, "max"): "float.MaxValue",
        (Type.FLOAT, "lowest"): "float.MinValue",
        (Type.SINT32, "max"): "int.MaxValue",
        (Type.SINT32, "min"): "int.MinValue",
        (Type.SINT64, "max"): "long.MaxValue",
        (Type.SINT64, "min"): "long.MinValue",
        (Type.UINT32, "max"): "uint.MaxValue",
        (Type.UINT64, "max"): "ulong.MaxValue",
    }

    def native_exception(self, mapped_type: str) -> str | None:
        return _NATIVE_EXCEPTIONS.get(mapped_type)

    @staticmethod
    def message_arguments(native: str | None) -> str:
        """The arguments that pass a message to a constructor of the exception's base"""
        if native in _PARAMETER_NAME_FIRST:
            return "string.Empty, message"
        return "message"

    def exception_type(self, service: str, name: str, mapped_type: str) -> str | None:
        """The type an exception with no class of its own is thrown as, or None"""
        # The base class's alias, as our own exception_alias wraps this type
        alias = super().exception_alias(service, name, mapped_type)
        native = self.native_exception(mapped_type)
        return alias or (native if native in _SEALED_EXCEPTIONS else None)

    def stream_error(self) -> str | None:
        return "global::KRPC.Client.StreamException"

    def exception_alias(self, service: str, name: str, mapped_type: str) -> str | None:
        typ = self.exception_type(service, name, mapped_type)
        if typ is None:
            return None
        return "new %s (message)" % typ

    @staticmethod
    def qualified_class(service, name):
        """The fully qualified name of a class, enumeration or structure of a service"""
        return "global::KRPC.Client.Services.%s.%s" % (service, type_name(name))

    def parse_type(self, typ):
        return self._parse_type(typ)

    def _parse_type(self, typ, interface=True):
        if typ is None:
            return "void"
        if isinstance(typ, ValueType):
            return self.type_map[typ.protobuf_type.code]
        if isinstance(typ, EventType):
            return "global::KRPC.Client.Event"
        if isinstance(typ, CallType):
            return "global::KRPC.Client.Procedure"
        if isinstance(typ, TupleType):
            return "global::System.Tuple<%s>" % ",".join(
                self._at_position(t) for t in typ.value_types
            )
        if isinstance(typ, ListType):
            if interface:
                name = "IList"
            else:
                name = "List"
            return "global::System.Collections.Generic.%s<%s>" % (
                name,
                self._at_position(typ.value_type),
            )
        if isinstance(typ, SetType):
            if interface:
                name = "global::System.Collections.Generic.ISet"
            else:
                name = "global::System.Collections.Generic.HashSet"
            return "%s<%s>" % (name, self._parse_type(typ.value_type))
        if isinstance(typ, DictionaryType):
            if interface:
                name = "IDictionary"
            else:
                name = "Dictionary"
            return "global::System.Collections.Generic.%s<%s,%s>" % (
                name,
                self._parse_type(typ.key_type),
                self._at_position(typ.value_type),
            )
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return self.qualified_class(
                typ.protobuf_type.service, typ.protobuf_type.name
            )
        raise RuntimeError("Unknown type '%s'" % str(typ))

    def _at_position(self, typ):
        """The C# type of a value at a position inside a collection. A value type takes the
        nullable form T? where the position can hold null; a reference type is nullable in C#
        already, and the generated stub names the position for the encoder instead."""
        name = self._parse_type(typ)
        if typ.nullable and self.takes_the_nullable_form(typ):
            return name + "?"
        return name

    @staticmethod
    def takes_the_nullable_form(typ):
        """Whether a value at a nullable position is written T?, which a C# value type is
        and a reference type is not."""
        if isinstance(typ, (EnumerationType, StructType)):
            return True
        return isinstance(typ, ValueType) and typ.protobuf_type.code not in (
            Type.STRING,
            Type.BYTES,
        )

    @staticmethod
    def default_is_null(typ):
        """Whether a parameter of the type defaults to null, and is given its default value
        when the call is encoded. C# requires a default value to be a compile-time constant,
        which a structure, collection or byte array is not."""
        if isinstance(typ, ValueType) and typ.protobuf_type.code == Type.BYTES:
            return True
        return isinstance(
            typ, (StructType, TupleType, ListType, SetType, DictionaryType)
        )

    def parse_default_value(self, value, typ):
        special = self.parse_special_value(value, typ)
        if special is not None:
            return special
        if isinstance(typ, ValueType) and typ.protobuf_type.code == Type.STRING:
            return '"%s"' % value
        if isinstance(typ, ValueType) and typ.protobuf_type.code == Type.BOOL:
            return "true" if value else "false"
        if isinstance(typ, ValueType) and typ.protobuf_type.code == Type.BYTES:
            return "new byte[] { %s }" % ", ".join("0x%02x" % x for x in value)
        if isinstance(typ, ValueType) and typ.protobuf_type.code == Type.FLOAT:
            return float32_literal(value) + "f"
        if isinstance(typ, ClassType) and value is None:
            return "null"
        if isinstance(typ, EnumerationType):
            return " | ".join(
                "%s.%s" % (self.parse_type(typ), self.parse_enum_value_name(name))
                for name in self.enum_value_names(value)
            )
        if value is None:
            return "null"
        if isinstance(typ, StructType):
            values = (
                self.parse_default_value(x, typ.field_types[i])
                for i, x in enumerate(value)
            )
            return "new %s (%s)" % (self.parse_type(typ), ", ".join(values))
        if isinstance(typ, TupleType):
            values = (
                self.parse_default_value(x, typ.value_types[i])
                for i, x in enumerate(value)
            )
            return "new %s (%s)" % (self._parse_type(typ, False), ", ".join(values))
        if isinstance(typ, ListType):
            values = (self.parse_default_value(x, typ.value_type) for x in value)
            return "new %s { %s }" % (self._parse_type(typ, False), ", ".join(values))
        if isinstance(typ, SetType):
            values = (self.parse_default_value(x, typ.value_type) for x in value)
            return "new %s { %s }" % (self._parse_type(typ, False), ", ".join(values))
        if isinstance(typ, DictionaryType):
            entries = (
                "{ %s, %s }"
                % (
                    self.parse_default_value(k, typ.key_type),
                    self.parse_default_value(v, typ.value_type),
                )
                for k, v in value.items()
            )
            return "new %s {%s}" % (self._parse_type(typ, False), ", ".join(entries))
        return str(value)
