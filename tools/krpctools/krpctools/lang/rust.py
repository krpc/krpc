import enum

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
from krpc.utils import snake_case, upper_snake_case, words

from .language import (
    VALUE_TYPE_NAMES,
    Language,
    error_name,
    float32_literal,
    string_literal,
)

# The name of the client's crate, as other crates use it
CRATE = "krpc"

# The services whose stubs ship in a crate other than the client's: the services of the
# conformance tests, in the crate of the test services
TEST_SERVICES = {
    "TestService",
    "TestService2",
    "ConformanceService",
    "DeprecatedService",
}
TEST_CRATE = "test_services"

# The longest tuple the runtime has a codec for
MAX_TUPLE = 6


def type_name(name):
    """The name of a type or an enumeration value in Rust's case: UpperCamelCase from the
    shared word splitting, with an acronym as one word, such as SasMode for SASMode"""
    return "_".join(
        "".join(word.capitalize() for word in words(part)) for part in name.split("_")
    )


def exception_type_name(name):
    """The name of the error type of an exception of a service, which ends in Error as a Rust
    error type does"""
    return type_name(error_name(name))


def flag_constant(name):
    """The name of the constant of a flags value"""
    return upper_snake_case(name)


def enum_value_name(name, flags):
    """The name of an enumeration value: a constant of a flags type, and a variant otherwise"""
    return flag_constant(name) if flags else type_name(name)


def module_name(service):
    """The name of the Rust module of a service"""
    return snake_case(service)


def crate_path(service):
    """The path of the module of a service, from a crate that uses the client"""
    crate = TEST_CRATE if service in TEST_SERVICES else CRATE
    return "%s::%s" % (crate, module_name(service))


class Unsupported(Exception):
    """A type the Rust client has no form for"""


def _fields_have(trait, typ, visiting):
    """Whether every field of a structure has a derived trait. A structure that holds itself
    has the trait if its other fields do, as a derive on a recursive type holds."""
    key = (typ.protobuf_type.service, typ.protobuf_type.name)
    if key in visiting:
        return True
    return all(trait(t, visiting | {key}) for t in typ.field_types)


class RustLanguage(Language):
    keywords = {
        "as",
        "async",
        "await",
        "break",
        "const",
        "continue",
        "crate",
        "dyn",
        "else",
        "enum",
        "extern",
        "false",
        "fn",
        "for",
        "gen",
        "if",
        "impl",
        "in",
        "let",
        "loop",
        "match",
        "mod",
        "move",
        "mut",
        "pub",
        "ref",
        "return",
        "self",
        "static",
        "struct",
        "super",
        "trait",
        "true",
        "type",
        "unsafe",
        "use",
        "where",
        "while",
        "abstract",
        "become",
        "box",
        "do",
        "final",
        "macro",
        "override",
        "priv",
        "try",
        "typeof",
        "unsized",
        "virtual",
        "yield",
        # The function that binds the static methods of a class to a connection
        "bind",
    }

    type_map = {
        Type.DOUBLE: "f64",
        Type.FLOAT: "f32",
        Type.SINT32: "i32",
        Type.SINT64: "i64",
        Type.UINT32: "u32",
        Type.UINT64: "u64",
        Type.BOOL: "bool",
        Type.STRING: "::std::string::String",
        Type.BYTES: "::std::vec::Vec<u8>",
    }

    special_values = {
        (Type.DOUBLE, "nan"): "f64::NAN",
        (Type.DOUBLE, "inf"): "f64::INFINITY",
        (Type.DOUBLE, "-inf"): "f64::NEG_INFINITY",
        (Type.DOUBLE, "max"): "f64::MAX",
        (Type.DOUBLE, "lowest"): "f64::MIN",
        (Type.FLOAT, "nan"): "f32::NAN",
        (Type.FLOAT, "inf"): "f32::INFINITY",
        (Type.FLOAT, "-inf"): "f32::NEG_INFINITY",
        (Type.FLOAT, "max"): "f32::MAX",
        (Type.FLOAT, "lowest"): "f32::MIN",
        (Type.SINT32, "max"): "i32::MAX",
        (Type.SINT32, "min"): "i32::MIN",
        (Type.SINT64, "max"): "i64::MAX",
        (Type.SINT64, "min"): "i64::MIN",
        (Type.UINT32, "max"): "u32::MAX",
        (Type.UINT64, "max"): "u64::MAX",
    }

    def __init__(self, service=None, root=CRATE, external=False):
        super().__init__()
        # The service whose module the names are written in, which names its own types
        # unqualified
        self.service = service
        # The path of the client's crate from the module: "crate" inside the client's crate
        self.root = root
        # Whether the names are written in a crate that uses the client and the test
        # services, which names every type by its crate
        self.external = external

    def parse_name(self, name):
        """A member, field or parameter name, in snake case"""
        return super().parse_name(snake_case(name))

    def member_name(self, name, setter=False):
        """The name of the function of a member, which for the setter of a property is named
        as a member Set<name>"""
        return self.parse_name("Set" + name if setter else name)

    def parse_enum_value_name(self, name):
        return type_name(name)

    def stream_error(self):
        return self.runtime("StreamError")

    def runtime(self, name):
        """A name in the client's crate"""
        return "%s::%s" % (self.root, name)

    def codec(self, name):
        return self.private("codec::" + name)

    def private(self, name):
        """A name in the runtime's interface to the stubs"""
        return self.runtime("__private::" + name)

    def qualified(self, service, name):
        """The path of a type of a service"""
        name = type_name(name)
        if service == self.service:
            return name
        if self.external:
            return "%s::%s" % (crate_path(service), name)
        if service in TEST_SERVICES:
            # The test services are modules of one crate
            if self.service in TEST_SERVICES:
                return "crate::%s::%s" % (module_name(service), name)
            raise Unsupported()
        return "%s::%s::%s" % (self.root, module_name(service), name)

    # Types

    def parse_type(self, typ):
        """The owned Rust type of a value"""
        if typ is None:
            return "()"
        rust_type = self._parse_type(typ)
        if typ.nullable:
            return "::std::option::Option<%s>" % rust_type
        return rust_type

    def _parse_type(self, typ):
        if isinstance(typ, ValueType):
            return self.type_map[typ.protobuf_type.code]
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return self.qualified(typ.protobuf_type.service, typ.protobuf_type.name)
        if isinstance(typ, ListType):
            return "::std::vec::Vec<%s>" % self.parse_type(typ.value_type)
        if isinstance(typ, SetType):
            self._check_hashable(typ.value_type)
            return "::std::collections::HashSet<%s>" % self.parse_type(typ.value_type)
        if isinstance(typ, DictionaryType):
            self._check_hashable(typ.key_type)
            return "::std::collections::HashMap<%s, %s>" % (
                self.parse_type(typ.key_type),
                self.parse_type(typ.value_type),
            )
        if isinstance(typ, TupleType):
            item = self.array_item_type(typ)
            if item is not None:
                return "[%s; %d]" % (item, len(typ.value_types))
            if len(typ.value_types) > MAX_TUPLE:
                raise Unsupported()
            return "(%s,)" % ", ".join(self.parse_type(t) for t in typ.value_types)
        if isinstance(typ, EventType):
            return self.runtime("Event")
        # The client has no calls as arguments
        if isinstance(typ, CallType):
            raise Unsupported()
        raise RuntimeError("Unknown type '%s'" % str(typ))

    def _check_hashable(self, typ):
        if not self.hashable(typ):
            raise Unsupported()

    def hashable(self, typ, visiting=frozenset()):
        """Whether the Rust type of a value has Eq and Hash"""
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code not in (Type.DOUBLE, Type.FLOAT)
        if isinstance(typ, (ClassType, EnumerationType)):
            return True
        if isinstance(typ, StructType):
            return _fields_have(self.hashable, typ, visiting)
        if isinstance(typ, ListType):
            return self.hashable(typ.value_type, visiting)
        if isinstance(typ, TupleType):
            return all(self.hashable(t, visiting) for t in typ.value_types)
        return False

    def orderable(self, typ, visiting=frozenset()):
        """Whether the Rust type of a value has PartialOrd"""
        if isinstance(typ, (ValueType, ClassType, EnumerationType)):
            return True
        if isinstance(typ, StructType):
            return _fields_have(self.orderable, typ, visiting)
        if isinstance(typ, ListType):
            return self.orderable(typ.value_type, visiting)
        if isinstance(typ, TupleType):
            return all(self.orderable(t, visiting) for t in typ.value_types)
        return False

    def has_default(self, typ, visiting=frozenset()):
        """Whether the Rust type of a value has Default"""
        if typ.nullable or isinstance(
            typ, (ValueType, ListType, SetType, DictionaryType)
        ):
            return True
        if isinstance(typ, StructType):
            return _fields_have(self.has_default, typ, visiting)
        if isinstance(typ, TupleType):
            return all(self.has_default(t, visiting) for t in typ.value_types)
        return False

    def by_value(self, typ):
        """Whether a parameter of the type is passed by value, as a copy or a small tuple,
        rather than by reference"""
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code not in (Type.STRING, Type.BYTES)
        return isinstance(typ, (EnumerationType, TupleType))

    def derefs(self, typ):
        """Whether a parameter of the type is passed as a slice, which an owned value derefs to"""
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code in (Type.STRING, Type.BYTES)
        return isinstance(typ, ListType)

    def parameter_type(self, typ, nullable=None):
        """The Rust type a parameter of the type is passed as. A nullable of False passes a
        type that can hold null without its null."""
        if self.by_value(typ):
            inner = self._parse_type(typ)
        elif isinstance(typ, ValueType) and typ.protobuf_type.code == Type.STRING:
            inner = "&str"
        elif isinstance(typ, ValueType) and typ.protobuf_type.code == Type.BYTES:
            inner = "&[u8]"
        elif isinstance(typ, ListType):
            inner = "&[%s]" % self.parse_type(typ.value_type)
        else:
            inner = "&" + self._parse_type(typ)
        if typ.nullable if nullable is None else nullable:
            return "::std::option::Option<%s>" % inner
        return inner

    def pass_owned(self, typ, name, optional):
        """The expression that passes an owned value, held in an Option where optional, as
        parameter_type passes a parameter of the type. A nullable parameter with a default
        holds an Option in the Option."""
        if self.by_value(typ):
            return name
        borrow = "as_deref" if self.derefs(typ) else "as_ref"
        if optional and typ.nullable:
            return "%s.as_ref().map(|x| x.%s())" % (name, borrow)
        if optional or typ.nullable:
            return "%s.%s()" % (name, borrow)
        return "&" + name

    def argument(self, position, name, typ, default):
        """The expression of the argument of a parameter, passed as parameter_type passes
        it, as an Option that is None to leave out an argument with a default"""
        encode = self.encoder(typ)
        by_value = self.by_value(typ)
        if default and typ.nullable:
            value = "%s.as_ref().map(Option::as_ref)" % name if by_value else name
            function = "arg_default_nullable"
        elif default or typ.nullable:
            value = "%s.as_ref()" % name if by_value else name
            function = "arg_default" if default else "arg_nullable"
        else:
            value = "&" + name if by_value else name
            function = "arg"
        call = "%s(%d, %s, %s)" % (self.codec(function), position, value, encode)
        if default:
            return call
        return "::std::option::Option::Some(%s)" % call

    # Codecs

    # The closure head and the arguments it passes on, and the method of an enumeration or
    # a structure, of each direction of a codec
    _DIRECTIONS = {
        "enc": ("|o, v|", "o, v", "__encode"),
        "dec": ("|c, d|", "c, d", "__decode"),
    }

    def encoder(self, typ):
        """The function that encodes a value of the type, ignoring whether it can hold null"""
        if isinstance(typ, ValueType):
            return self.codec("enc_" + VALUE_TYPE_NAMES[typ.protobuf_type.code])
        if isinstance(typ, ClassType):
            return "%s::<%s>" % (self.codec("enc_object"), self._parse_type(typ))
        if isinstance(typ, (EnumerationType, StructType)):
            return "%s::__encode" % self._parse_type(typ)
        if isinstance(typ, ListType):
            return "|o, v| %s(o, v, %s)" % (
                self.codec("enc_list"),
                self.nested_encoder(typ.value_type),
            )
        if isinstance(typ, SetType):
            return "|o, v| %s(o, v, %s)" % (
                self.codec("enc_set"),
                self.nested_encoder(typ.value_type),
            )
        if isinstance(typ, DictionaryType):
            return "|o, v| %s(o, v, %s, %s)" % (
                self.codec("enc_dictionary"),
                self.nested_encoder(typ.key_type),
                self.nested_encoder(typ.value_type),
            )
        if isinstance(typ, TupleType):
            if self.array_item_type(typ) is not None:
                return "|o, v| %s(o, v, %s)" % (
                    self.codec("enc_array"),
                    self.nested_encoder(typ.value_types[0]),
                )
            return "|o, v| %s(o, v, %s)" % (
                self.codec("enc_tuple%d" % len(typ.value_types)),
                ", ".join(self.nested_encoder(t) for t in typ.value_types),
            )
        raise Unsupported()

    def nested_encoder(self, typ):
        """The function that encodes a value inside a collection or a structure, with the
        presence bool of a type that can hold null"""
        return self._nested(typ, "enc")

    def decoder(self, typ):
        """The function that decodes a value of the type, ignoring whether it can hold null"""
        return self._codec(typ, "dec")

    def nested_decoder(self, typ):
        return self._nested(typ, "dec")

    def _codec(self, typ, direction):
        head, args, method = self._DIRECTIONS[direction]

        def composite(function, *items):
            """A closure calling a codec function with the codecs of the items"""
            return "%s %s(%s, %s)" % (
                head,
                self.codec("%s_%s" % (direction, function)),
                args,
                ", ".join(self._nested(t, direction) for t in items),
            )

        if isinstance(typ, ValueType):
            name = VALUE_TYPE_NAMES[typ.protobuf_type.code]
            return self.codec("%s_%s" % (direction, name))
        # A call is an argument, and never a result
        if isinstance(typ, CallType) and direction == "enc":
            return self.codec("enc_procedure")
        if isinstance(typ, ClassType):
            function = self.codec(direction + "_object")
            return "%s::<%s>" % (function, self._parse_type(typ))
        if isinstance(typ, (EnumerationType, StructType)):
            return "%s::%s" % (self._parse_type(typ), method)
        if isinstance(typ, ListType):
            return composite("list", typ.value_type)
        if isinstance(typ, SetType):
            return composite("set", typ.value_type)
        if isinstance(typ, DictionaryType):
            return composite("dictionary", typ.key_type, typ.value_type)
        if isinstance(typ, TupleType):
            if self.array_item_type(typ) is not None:
                return composite("array", typ.value_types[0])
            return composite("tuple%d" % len(typ.value_types), *typ.value_types)
        raise Unsupported()

    def _nested(self, typ, direction):
        if typ.nullable:
            head, args, _ = self._DIRECTIONS[direction]
            return "%s %s(%s, %s)" % (
                head,
                self.codec(direction + "_nullable"),
                args,
                self._codec(typ, direction),
            )
        return self._codec(typ, direction)

    def result_decoder(self, typ):
        """The function that decodes the result of a call, which is None for null"""
        if typ is None:
            return self.codec("result_void")
        if typ.nullable:
            return "|c, d| %s(c, d, %s)" % (
                self.codec("result_nullable"),
                self.decoder(typ),
            )
        return "|c, d| %s(c, d, %s)" % (self.codec("result"), self.decoder(typ))

    # Default values

    def parse_default_value(self, value, typ):
        """A default value as the documentation shows it, in Rust syntax"""
        if value is None:
            return "None"
        text = self.default_value(value, typ)
        return "Some(%s)" % text if typ.nullable else text

    def default_value(self, value, typ):
        """A default value that is not null as the documentation shows it, in Rust syntax"""
        special = self.parse_special_value(value, typ)
        if special is not None:
            return special
        if isinstance(typ, ValueType):
            code = typ.protobuf_type.code
            if code in (Type.DOUBLE, Type.FLOAT):
                if code == Type.FLOAT:
                    return float32_literal(value)
                return repr(float(value))
            if code == Type.BOOL:
                return "true" if value else "false"
            if code == Type.STRING:
                return '"%s"' % string_literal(value)
            if code == Type.BYTES:
                return "[%s]" % ", ".join("0x%02x" % x for x in value)
            return str(value)
        if isinstance(typ, EnumerationType):
            names = self.enum_value_names(value)
            path = self._parse_type(typ)
            if not names:
                return "%s::empty()" % path
            constant = flag_constant if isinstance(value, enum.Flag) else type_name
            return " | ".join("%s::%s" % (path, constant(name)) for name in names)
        if isinstance(typ, TupleType):
            items = ", ".join(
                self.parse_default_value(x, typ.value_types[i])
                for i, x in enumerate(value)
            )
            if self.array_item_type(typ) is not None:
                return "[%s]" % items
            return "(%s,)" % items
        if isinstance(typ, StructType):
            return "%s { .. }" % self._parse_type(typ)
        if isinstance(typ, (ListType, SetType)):
            return "[%s]" % ", ".join(
                self.parse_default_value(x, typ.value_type) for x in value
            )
        if isinstance(typ, DictionaryType):
            return "{%s}" % ", ".join(
                "%s: %s"
                % (
                    self.parse_default_value(k, typ.key_type),
                    self.parse_default_value(v, typ.value_type),
                )
                for k, v in value.items()
            )
        return str(value)
