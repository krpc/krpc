from krpc.schema.KRPC_pb2 import Type
from krpc.types import (
    ClassType,
    DictionaryType,
    EnumerationType,
    EventType,
    ListType,
    MessageType,
    SetType,
    StreamType,
    TupleType,
    ValueType,
)

from .language import Language

# The words after KRPC_ that start the library's macros, and the generated macros that name a
# service second. A service of one of these names takes a trailing underscore in the macros that
# name it first, the enumeration values. A test checks the library's words against its sources
LIBRARY_PREFIXES = frozenset(
    [
        "ALLOC",
        "BUFFER",
        "BYTES",
        "CALLBACK",
        "CAUSE",
        "CUSTOM",
        "DEPRECATED",
        "ERROR",
        "EXCEPTION",
        "FAIL",
        "FAILURES",
        "FREE",
        "HAS",
        "IS",
        "MUTE",
        "NO",
        "NULL",
        "PLATFORM",
        "PORT",
        "PRINT",
        "PRINTS",
        "PROTOCOL",
        "RESULT",
        "RETURN",
        "SEND",
        "SET",
        "SIZE",
        "TRANSPORT",
    ]
)
GENERATED_PREFIXES = frozenset(
    ["CLASS", "ENUMERATION", "EXCEPTION", "FIELD", "IMPL", "STRUCT", "TYPE"]
)
# The options the CMake and Bazel builds define
BUILD_PREFIXES = frozenset(["FETCH", "REGENERATE"])


def enum_value_macro(service, enumeration, value):
    """The macro of an enumeration value, KRPC_<SERVICE>_<ENUMERATION>_<VALUE>, with the
    service escaped where it would start a macro of the library's"""
    prefix = service.upper()
    if prefix in LIBRARY_PREFIXES | GENERATED_PREFIXES | BUILD_PREFIXES:
        prefix += "_"
    return "KRPC_%s_%s_%s" % (prefix, enumeration.upper(), value.upper())


class CnanoLanguage(Language):
    _collection_types: list
    keywords = set(
        [
            "alignas",
            "alignof",
            "and",
            "and_eq",
            "asm",
            "auto",
            "bitand",
            "bitor",
            "bool",
            "break",
            "case",
            "catch",
            "char",
            "char16_t",
            "char32_t",
            "class",
            "compl",
            "concept",
            "const",
            "constexpr",
            "const_cast",
            "continue",
            "decltype",
            "default",
            "delete",
            "do",
            "double",
            "dynamic_cast",
            "else",
            "enum",
            "explicit",
            "export",
            "extern",
            "false",
            "float",
            "for",
            "friend",
            "goto",
            "if",
            "inline",
            "int",
            "long",
            "mutable",
            "namespace",
            "new",
            "noexcept",
            "not",
            "not_eq",
            "nullptr",
            "operator",
            "or",
            "or_eq",
            "private",
            "protected",
            "public",
            "register",
            "reinterpret_cast",
            "requires",
            "return",
            "short",
            "signed",
            "sizeof",
            "static",
            "static_assert",
            "static_cast",
            "struct",
            "switch",
            "template",
            "this",
            "thread_local",
            "throw",
            "true",
            "try",
            "typedef",
            "typeid",
            "typename",
            "union",
            "unsigned",
            "using",
            "virtual",
            "void",
            "volatile",
            "wchar_t",
            "while",
            "xor",
            "xor_eq",
        ]
    )

    type_map = {
        Type.DOUBLE: "double",
        Type.FLOAT: "float",
        Type.SINT32: "int32_t",
        Type.SINT64: "int64_t",
        Type.UINT32: "uint32_t",
        Type.UINT64: "uint64_t",
        Type.BOOL: "bool",
        Type.STRING: "char *",
        Type.BYTES: "krpc_bytes_t",
    }

    type_name_map = {
        Type.DOUBLE: "double",
        Type.FLOAT: "float",
        Type.SINT32: "int32",
        Type.SINT64: "int64",
        Type.UINT32: "uint32",
        Type.UINT64: "uint64",
        Type.BOOL: "bool",
        Type.STRING: "string",
        Type.BYTES: "bytes",
    }

    value_map = {"null": "nullptr"}

    # The locals of a generated function, the parameters it adds, and the standard names
    # its signature and body use
    parameter_reserved = frozenset(
        [
            "_call",
            "_arguments",
            "_result",
            "_stream",
            "connection",
            "instance",
            "procedureCall",
            "returnValue",
            "returnValueIsNull",
            "NULL",
            "size_t",
            "int32_t",
            "int64_t",
            "uint32_t",
            "uint64_t",
        ]
    )

    def add_collection_type(self, typ):
        if isinstance(typ, TupleType):
            for value_type in typ.value_types:
                self.add_collection_type(value_type)
        elif isinstance(typ, (ListType, SetType)):
            self.add_collection_type(typ.value_type)
        elif isinstance(typ, DictionaryType):
            self.add_collection_type(typ.key_type)
            self.add_collection_type(typ.value_type)
        else:
            return
        if typ not in self._collection_types:
            self._collection_types.append(typ)

    def parse_type(self, typ):
        ptr = True
        self.add_collection_type(typ)
        if isinstance(typ, ValueType):
            ctype = self.type_map[typ.protobuf_type.code]
            ptr = False
        elif isinstance(typ, (StreamType, EventType)):
            ctype = self.type_map[Type.UINT64]
            ptr = False
        elif isinstance(typ, MessageType):
            ctype = "krpc_schema_%s" % typ.message_type.__name__
        elif isinstance(typ, ListType):
            ctype = "krpc_list_%s_t" % self.parse_type_name(typ.value_type)
        elif isinstance(typ, SetType):
            ctype = "krpc_set_%s_t" % self.parse_type_name(typ.value_type)
        elif isinstance(typ, DictionaryType):
            ctype = "krpc_dictionary_%s_%s_t" % (
                self.parse_type_name(typ.key_type),
                self.parse_type_name(typ.value_type),
            )
        elif isinstance(typ, TupleType):
            ctype = "krpc_tuple_%s_t" % "_".join(
                self.parse_type_name(t) for t in typ.value_types
            )
        elif isinstance(typ, (ClassType, EnumerationType)):
            ctype = "krpc_%s_%s_t" % (typ.protobuf_type.service, typ.protobuf_type.name)
            ptr = False
        else:
            raise RuntimeError("Unknown type " + str(typ))
        # Note:
        #  name - name of the type used in encode/decode function names
        #  ctype - C type for the kRPC type
        #  cvtype - C 'value' type that is, for example,
        #           passed as an argument to functions
        #  ccvtype - const version of cvtype
        #  getval - gets the value from a pointer
        #  getptr - gets a pointer for a value
        #  structgetval - gets a value from a struct
        #  structgetptr - gets a pointer for a value in a struct
        #                 (equivalent to structgetval then getptr)
        #  removeconst - removes constness from a pointer for a value
        return {
            "name": self.parse_type_name(typ),
            "ctype": ctype,
            "cvtype": "%s *" % ctype if ptr else ctype,
            "ccvtype": (
                "const %s *" % ctype
                if ptr
                else ("const " + ctype if ctype.endswith("*") else ctype)
            ),
            "getval": "" if ptr else "*",
            "getptr": "" if ptr else "&",
            "structgetval": "&" if ptr else "",
            "structgetptr": "&",
            "removeconst": "(%s*)" % ctype if ptr else "",
        }

    def parse_collection_type(self, typ):
        result = self.parse_type(typ)
        if isinstance(typ, TupleType):
            result.update(
                {"value_types": [self.parse_type(t) for t in typ.value_types]}
            )
        elif isinstance(typ, (ListType, SetType)):
            result.update({"value_type": self.parse_type(typ.value_type)})
        elif isinstance(typ, DictionaryType):
            result.update(
                {
                    "key_type": self.parse_type(typ.key_type),
                    "value_type": self.parse_type(typ.value_type),
                }
            )
        else:
            raise RuntimeError("Unknown type " + str(typ))
        return result

    def parse_type_name(self, typ):
        if isinstance(typ, ValueType):
            return self.type_name_map[typ.protobuf_type.code]
        if isinstance(typ, (StreamType, EventType)):
            return self.type_name_map[Type.UINT64]
        if isinstance(typ, MessageType):
            return "message_%s" % typ.message_type.__name__
        if isinstance(typ, ListType):
            return "list_%s" % self.parse_type_name(typ.value_type)
        if isinstance(typ, SetType):
            return "set_%s" % self.parse_type_name(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "dictionary_%s_%s" % (
                self.parse_type_name(typ.key_type),
                self.parse_type_name(typ.value_type),
            )
        if isinstance(typ, TupleType):
            return "tuple_%s" % "_".join(
                self.parse_type_name(t) for t in typ.value_types
            )
        if isinstance(typ, ClassType):
            return "object"
        if isinstance(typ, EnumerationType):
            return "enum"
        raise RuntimeError("Unknown type " + str(typ))

    def parse_return_type(self, typ):
        if typ is None:
            return {"ctype": "void", "cvtype": None, "name": None}
        typ = self.parse_type(typ)
        typ["cvtype"] = typ["ctype"] + " *"
        typ["ccvtype"] = typ["cvtype"]
        return typ

    def parse_parameter_type(self, typ):
        return self.parse_type(typ)

    @staticmethod
    def passes_null_by_pointer(typ):
        """Whether a nullable parameter of the type is passed as a pointer, which is NULL for
        null. A scalar or enumeration has no null value of its own. A string or collection
        is a pointer already, and a class is KRPC_NULL."""
        if not typ.nullable:
            return False
        if isinstance(typ, EnumerationType):
            return True
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code != Type.STRING
        return False

    @staticmethod
    def returns_null_flag(typ):
        """Whether a nullable return value of the type comes with a flag saying whether it
        is null. A class return is KRPC_NULL for null."""
        return typ is not None and typ.nullable and not isinstance(typ, ClassType)
