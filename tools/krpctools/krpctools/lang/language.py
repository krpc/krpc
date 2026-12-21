import math
import struct
from collections.abc import Collection

# The extremes come from the python client, which krpctools already builds on. They describe
# the protobuf types rather than anything about python, so every language's generator reads
# them from here, and the python generator matches a default value against the very constant
# it goes on to name.
from krpc.limits import (
    DOUBLE_LOWEST,
    DOUBLE_MAX,
    FLOAT_LOWEST,
    FLOAT_MAX,
    SINT32_MAX,
    SINT32_MIN,
    SINT64_MAX,
    SINT64_MIN,
    UINT32_MAX,
    UINT64_MAX,
)
from krpc.schema.KRPC_pb2 import Type
from krpc.types import STREAM_REMOVED, ValueType

# The services of kRPC for KSA, whose stubs ship with the mod and not in the clients
KSA_SERVICES = frozenset(["KSA", "KFS"])

# The finite extremes of the floating point types, by protobuf type code. They are named
# "lowest" rather than "min" because C++ numeric_limits<T>::min() is the smallest positive
# normal for a float, so "min" would name two different things across the two families.
_FLOAT_EXTREMES = {
    Type.DOUBLE: {"max": DOUBLE_MAX, "lowest": DOUBLE_LOWEST},
    Type.FLOAT: {"max": FLOAT_MAX, "lowest": FLOAT_LOWEST},
}

# The extremes of the integer types, by protobuf type code. The unsigned minimum is zero and
# needs no name. BOOL is deliberately absent, as Python's True and False are integers.
_INTEGER_EXTREMES = {
    Type.SINT32: {"max": SINT32_MAX, "min": SINT32_MIN},
    Type.SINT64: {"max": SINT64_MAX, "min": SINT64_MIN},
    Type.UINT32: {"max": UINT32_MAX},
    Type.UINT64: {"max": UINT64_MAX},
}


def error_name(name: str) -> str:
    """The name of an exception of a service as an error type, for a language whose error
    types end in Error: a trailing Exception becomes Error, and another name gains it"""
    if name.endswith("Exception"):
        return name.removesuffix("Exception") + "Error"
    if name.endswith("Error"):
        return name
    return name + "Error"


def special_value_name(value, typ):
    """The symbolic name of value, if it is a special value of the value type typ,
    otherwise None."""
    if value is None or not isinstance(typ, ValueType):
        return None
    code = typ.protobuf_type.code
    if code in _FLOAT_EXTREMES:
        if math.isnan(value):
            return "nan"
        if math.isinf(value):
            return "inf" if value > 0 else "-inf"
        extremes = _FLOAT_EXTREMES[code]
    elif code in _INTEGER_EXTREMES:
        extremes = _INTEGER_EXTREMES[code]
    else:
        return None
    for name, extreme in extremes.items():
        if value == extreme:
            return name
    return None


def narrow_float32(value):
    """The value rounded to the nearest 32-bit float."""
    return struct.unpack("<f", struct.pack("<f", value))[0]


def float32_literal(value):
    """Decimal text with the fewest significant digits that reads as the same 32-bit float."""
    for precision in range(1, 10):
        candidate = float("%.*g" % (precision, value))
        try:
            narrowed = narrow_float32(candidate)
        except OverflowError:
            # Rounding took the text past the largest float, as it does for the four
            # digits of 3.403e+38, so it is not this value however it is read
            continue
        if narrowed == value:
            # Python float text, which keeps the .0 of a whole number
            return repr(candidate)
    return repr(float(value))


def string_literal(text):
    """Text escaped for a double-quoted string literal, in each language clientgen writes one"""
    return text.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n")


# The name of each value type, as the codecs of a client and the fields of a conformance Value
# name it
VALUE_TYPE_NAMES = {
    Type.DOUBLE: "double",
    Type.FLOAT: "float",
    Type.SINT32: "sint32",
    Type.SINT64: "sint64",
    Type.UINT32: "uint32",
    Type.UINT64: "uint64",
    Type.BOOL: "bool",
    Type.STRING: "string",
    Type.BYTES: "bytes",
}


class Language:
    # Language source for each special value, keyed by (protobuf type code, symbolic name).
    # A value with no entry is written as an ordinary literal.
    special_values = {}

    # Set by a language with reserved words, or with values named differently
    keywords: Collection[str]
    value_map: dict[str, str]

    # The names the generated code declares beside a procedure's parameters. A parameter of
    # one of these names takes a trailing underscore, as a keyword does.
    parameter_reserved: Collection[str] = ()

    def __init__(self):
        self.module = None

    def parse_name(self, name):
        if hasattr(self, "keywords") and name in self.keywords:
            return "%s_" % name
        return name

    def parse_parameter_name(self, name):
        name = self.parse_name(name)
        return "%s_" % name if name in self.parameter_reserved else name

    def parse_enum_value_name(self, name):
        """The name of a value of an enumeration, as the enumeration declares it"""
        return self.parse_name(name)

    @staticmethod
    def enum_value_names(value):
        """The names of the declared values an enumeration value is, or the names of those a
        combination of flags holds"""
        # Before Python 3.11, a combination has no name
        if value.name is not None:
            return value.name.split("|")
        return [
            x.name
            for x in type(value).__members__.values()
            if x.value != 0 and x.value & (x.value - 1) == 0 and value.value & x.value
        ]

    def array_item_type(self, typ):
        """The type of the values of a tuple whose values share one type, which a language
        with arrays gives as an array, or None for a tuple of mixed types"""
        items = {self.parse_type(t) for t in typ.value_types}
        return items.pop() if len(items) == 1 else None

    def parse_type(self, typ):
        raise NotImplementedError

    def parse_default_value(self, value, typ) -> str | None:
        return None

    def native_exception(self, mapped_type: str) -> str | None:
        """The language's own exception that an exception with the given mapped type stands
        for, or None if there is none"""
        return None

    def exception_alias(self, service: str, name: str, mapped_type: str) -> str | None:
        """The native form of an exception that gets no class of its own, or None for one that
        does: the type its generated name is an alias of, or in a language with no type
        aliases, the expression that creates it from message"""
        # The server removes a stream with this exception, raised as the client's stream error
        if (service, name) == STREAM_REMOVED:
            return self.stream_error()
        return None

    def stream_error(self) -> str | None:
        """The client's type of a stream removal, which KRPC.StreamRemovedException is raised
        as, or None for a client with no stream error type of its own"""
        return None

    def parse_special_value(self, value, typ):
        """The language's source for value, if it is a special value the language names,
        otherwise None."""
        name = special_value_name(value, typ)
        if name is None:
            return None
        return self.special_values.get((typ.protobuf_type.code, name))
