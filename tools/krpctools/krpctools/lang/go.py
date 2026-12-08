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
from krpc.utils import lower_camel_case

from .language import Language, float32_literal, string_literal

# The import path of the client's module, whose root package is the runtime and holds the
# stubs of the KRPC service
MODULE = "github.com/krpc/krpc-go"

# The service whose stubs are in the runtime's package
RUNTIME_SERVICE = "KRPC"


# The names a service's package declares for itself, which a type of the service escapes
GENERATED_TYPE_NAMES = frozenset(["New", "Service"])


def type_name(name):
    """The name of a class, enumeration, structure or exception of a service, with a trailing
    underscore where it is a name the package declares for itself"""
    return name + "_" if name in GENERATED_TYPE_NAMES else name


def exception_type_name(name):
    """The name of the error type of an exception of a service, which ends in Error as a Go
    error type does: a trailing Exception becomes Error, and another name gains it"""
    if name.endswith("Exception"):
        name = name.removesuffix("Exception") + "Error"
    elif not name.endswith("Error"):
        name += "Error"
    return type_name(name)


def codec_name(name):
    """The name of the exported codec of a class, enumeration or structure"""
    return name + "Codec"


def enum_constant(enum, value):
    """The name of the constant of a value of an enumeration"""
    return enum + value


def option_functions(parameters):
    """The name of the option function of each parameter with a default, from (owner, member,
    parameter name, Go type) for every such parameter of a service. An option serves every
    procedure with a parameter of its name, unless the service uses the name with two types,
    when it takes the name of its procedure too."""
    types = {}
    for _, _, name, go_type in parameters:
        types.setdefault(name, set()).add(go_type)
    names = {}
    for owner, member, name, _ in parameters:
        upper = name[:1].upper() + name[1:]
        key = upper if len(types[name]) == 1 else (owner or "") + member + upper
        names[(owner, member, name)] = "With" + key
    return names


def member_path(kind, owner, name):
    """The name of a member of a service as its package declares it: a method of Service, a
    method of a class, or for a static method, a function named by its class"""
    if kind == "static":
        return owner + name
    if owner:
        return type_name(owner) + "." + name
    return "Service." + name


def option_interface(owner, name):
    """The interface of the options of a function or method"""
    return (owner or "") + name + "Option"


def option_type_name(function, interfaces):
    """The type of an option function, named by the function without its With. One named as an
    option interface of the package takes an underscore, as in Foo_Option."""
    key = function.removeprefix("With")
    return key + ("_" if key + "Option" in interfaces else "") + "Option"


def package_name(service):
    """The name of the Go package of a service"""
    return service.lower()


def is_pointer(typ):
    """Whether the Go type of a type is a pointer: a type that can hold null, apart from an
    object, whose zero value is null"""
    return typ.nullable and not isinstance(typ, ClassType)


# The services of no game, whose packages are at the module's root: the core's, and those of
# the tests, as tools/krpctools/services.bzl has them
ROOT_SERVICES = frozenset(
    ["KRPC", "StdLib", "TestService", "ConformanceService", "DeprecatedService"]
)


def import_path(service):
    """The import path of the Go package of a service, for a service generated without an
    --include for it. A service of no game is at the module's root, and another is taken to be
    a KSP service, under ksp/."""
    if service == RUNTIME_SERVICE:
        return MODULE
    if service in ROOT_SERVICES:
        return "%s/%s" % (MODULE, package_name(service))
    return "%s/ksp/%s" % (MODULE, package_name(service))


class Unsupported(Exception):
    """A type the Go client has no form for"""


class GoLanguage(Language):
    # The names a generated function uses for its own variables and receivers
    parameter_reserved = {
        "ctx",
        "conn",
        "opts",
        "args",
        "o",
        "err",
        "krpc",
        "context",
        "s",
        "b",
    }

    # The names an object promotes from the embedded krpc.Object, which a member of a class
    # escapes
    reserved_member_names = {"Object", "ID", "Connection"}

    # The methods of krpc.Object a program calls on any object, which no member of a class
    # may hide
    object_methods = {"IsNull", "String", "Equal", "Compare"}

    value_map = {"null": "nil"}

    special_values = {
        (Type.DOUBLE, "nan"): "math.NaN()",
        (Type.DOUBLE, "inf"): "math.Inf(1)",
        (Type.DOUBLE, "-inf"): "math.Inf(-1)",
        (Type.DOUBLE, "max"): "math.MaxFloat64",
        (Type.DOUBLE, "lowest"): "-math.MaxFloat64",
        (Type.FLOAT, "nan"): "float32(math.NaN())",
        (Type.FLOAT, "inf"): "float32(math.Inf(1))",
        (Type.FLOAT, "-inf"): "float32(math.Inf(-1))",
        (Type.FLOAT, "max"): "math.MaxFloat32",
        (Type.FLOAT, "lowest"): "-math.MaxFloat32",
        (Type.SINT32, "max"): "math.MaxInt32",
        (Type.SINT32, "min"): "math.MinInt32",
        (Type.SINT64, "max"): "math.MaxInt64",
        (Type.SINT64, "min"): "math.MinInt64",
        (Type.UINT32, "max"): "math.MaxUint32",
        (Type.UINT64, "max"): "math.MaxUint64",
    }

    keywords = {
        "break",
        "case",
        "chan",
        "const",
        "continue",
        "default",
        "defer",
        "else",
        "fallthrough",
        "for",
        "func",
        "go",
        "goto",
        "if",
        "import",
        "interface",
        "map",
        "package",
        "range",
        "return",
        "select",
        "struct",
        "switch",
        "type",
        "var",
    }

    type_map = {
        Type.DOUBLE: "float64",
        Type.FLOAT: "float32",
        Type.SINT32: "int32",
        Type.SINT64: "int64",
        Type.UINT32: "uint32",
        Type.UINT64: "uint64",
        Type.BOOL: "bool",
        Type.STRING: "string",
        Type.BYTES: "[]byte",
    }

    codec_map = {
        Type.DOUBLE: "Double",
        Type.FLOAT: "Float",
        Type.SINT32: "Sint32",
        Type.SINT64: "Sint64",
        Type.UINT32: "Uint32",
        Type.UINT64: "Uint64",
        Type.BOOL: "Bool",
        Type.STRING: "String",
        Type.BYTES: "Bytes",
    }

    def class_member_name(self, name):
        """The name of a method of a class, escaped where the embedded Object promotes a
        method of the name"""
        return name + "_" if name in self.reserved_member_names else name

    def check_class_member(self, cls, name, base=None):
        """Fails for a method or property of a class that would hide a method of krpc.Object,
        or that has the name of the base class the class embeds"""
        if name in self.object_methods:
            raise RuntimeError(
                "%s.%s hides the %s method of krpc.Object, which the Go client has no "
                "other name for" % (cls, name, name)
            )
        if name == base:
            raise RuntimeError(
                "%s.%s has the name of its base class, the field the class embeds"
                % (cls, name)
            )

    @staticmethod
    def check_struct_field(struct, name):
        """Fails for a field of a structure that has the name of its Equal or Compare
        method"""
        if name in ("Equal", "Compare"):
            raise RuntimeError(
                "%s.%s has the name of the structure's %s method" % (struct, name, name)
            )

    def array_item_type(self, typ):
        """The Go type of the values of a tuple whose values share one type, which is an
        array, or None for a tuple of mixed types"""
        items = {self.parse_type(t) for t in typ.value_types}
        return items.pop() if len(items) == 1 else None

    def array_type(self, typ):
        """The array type of a tuple whose values share one type, ignoring whether the tuple
        is nullable, or None for a tuple of mixed types"""
        item = self.array_item_type(typ)
        return None if item is None else "[%d]%s" % (len(typ.value_types), item)

    def __init__(self, service=None):
        super().__init__()
        # The service whose package the names are written in, which names its own types
        # unqualified
        self.service = service

    def parse_name(self, name):
        """The name of a parameter, a local variable"""
        return super().parse_name(lower_camel_case(name))

    def runtime(self, name):
        """A name in the runtime's package"""
        if self.service == RUNTIME_SERVICE:
            return name
        return "krpc." + name

    def qualified(self, service, name, escape=True):
        """The name of a type of a service, or another name its package declares"""
        if escape:
            name = type_name(name)
        if service == self.service:
            return name
        return "%s.%s" % (package_name(service), name)

    def parse_type(self, typ):
        if typ is None:
            return ""
        go_type = self.value_type(typ)
        if is_pointer(typ):
            return "*" + go_type
        return go_type

    def value_type(self, typ):
        """The Go type of a non-null value of a type, which a pointer points to"""
        if isinstance(typ, ValueType):
            return self.type_map[typ.protobuf_type.code]
        if isinstance(typ, CallType):
            return self.runtime("Procedure")
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return self.qualified(typ.protobuf_type.service, typ.protobuf_type.name)
        if isinstance(typ, ListType):
            return "[]" + self.parse_type(typ.value_type)
        if isinstance(typ, SetType):
            return "map[%s]struct{}" % self._key_type(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "map[%s]%s" % (
                self._key_type(typ.key_type),
                self.parse_type(typ.value_type),
            )
        if isinstance(typ, TupleType):
            array = self.array_type(typ)
            if array is not None:
                return array
            return "%s[%s]" % (
                self.runtime("Tuple%d" % len(typ.value_types)),
                ", ".join(self.parse_type(t) for t in typ.value_types),
            )
        if isinstance(typ, EventType):
            return "*" + self.runtime("Event")
        raise RuntimeError("Unknown type '%s'" % str(typ))

    def _key_type(self, typ):
        """The type of a map key. A pointer key compares by address, so a nullable key or set
        element has no form, apart from an object, whose zero value is null."""
        if is_pointer(typ):
            raise Unsupported()
        return self.parse_type(typ)

    def stream_error(self):
        return self.runtime("StreamError")

    def parse_default_value(self, value, typ):
        """A default value as the documentation shows it, in Go syntax"""
        if value is None:
            return "nil"
        special = self.parse_special_value(value, typ)
        if special is not None:
            return special
        if isinstance(typ, ValueType):
            code = typ.protobuf_type.code
            if code == Type.FLOAT:
                return float32_literal(value)
            if code == Type.DOUBLE:
                return repr(value)
            if code == Type.BOOL:
                return "true" if value else "false"
            if code == Type.STRING:
                return '"%s"' % string_literal(value)
            if code == Type.BYTES:
                return "[]byte{%s}" % ", ".join("0x%02x" % x for x in value)
            return str(value)
        if isinstance(typ, EnumerationType):
            names = self.enum_value_names(value)
            if not names:
                return "0"
            return " | ".join(
                self.qualified(
                    typ.protobuf_type.service,
                    enum_constant(typ.protobuf_type.name, name),
                    escape=False,
                )
                for name in names
            )
        if isinstance(typ, (StructType, TupleType)):
            types = typ.field_types if isinstance(typ, StructType) else typ.value_types
            return "%s{%s}" % (
                self.value_type(typ),
                ", ".join(
                    self.parse_default_value(x, types[i]) for i, x in enumerate(value)
                ),
            )
        if isinstance(typ, ListType):
            return "%s{%s}" % (
                self.value_type(typ),
                ", ".join(self.parse_default_value(x, typ.value_type) for x in value),
            )
        if isinstance(typ, SetType):
            return "%s{%s}" % (
                self.value_type(typ),
                ", ".join(
                    "%s: {}" % self.parse_default_value(x, typ.value_type)
                    for x in value
                ),
            )
        if isinstance(typ, DictionaryType):
            return "%s{%s}" % (
                self.value_type(typ),
                ", ".join(
                    "%s: %s"
                    % (
                        self.parse_default_value(k, typ.key_type),
                        self.parse_default_value(v, typ.value_type),
                    )
                    for k, v in value.items()
                ),
            )
        return str(value)
