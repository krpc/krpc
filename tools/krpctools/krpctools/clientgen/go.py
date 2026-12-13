"""The Go stubs of a service: one package per service, whose members call the procedures
through the runtime. A parameter with a default is passed as an option, of a type the
package declares once per parameter name."""

import collections
import re
import textwrap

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

from ..lang.go import (
    GENERATED_TYPE_NAMES,
    MODULE,
    RUNTIME_SERVICE,
    GoLanguage,
    Unsupported,
    codec_name,
    enum_constant,
    exception_type_name,
    import_path,
    is_pointer,
    member_path,
    option_functions,
    option_interface,
    option_type_name,
    package_name,
    type_name,
)
from . import crefs
from .docparser import DocParser
from .generator import Generator, is_streamed

# The longest line of a doc comment, before the "// " prefix
DOC_WIDTH = 90

# The error types the runtime package declares by hand
RUNTIME_ERROR_TYPES = frozenset(
    [
        "ConnectionError",
        "EncodingError",
        "RemoteError",
        "ServerError",
        "StreamError",
        "UsageError",
    ]
)


def _deprecation(info):
    """The deprecation paragraph of a doc comment"""
    return "Deprecated: " + (info["deprecated_reason"] or "do not use.")


def _deprecation_comment(info):
    """The deprecation paragraph to end a one line doc comment with, if the member is
    deprecated"""
    if not info["deprecated"]:
        return ""
    return "\n//\n" + _comment(_deprecation(info))


def _comment(text, indent=""):
    """Text as the lines of a Go comment"""
    if not text:
        return ""
    lines = []
    for paragraph in text.strip("\n").split("\n"):
        if paragraph == "":
            lines.append(indent + "//")
        elif paragraph.startswith("  "):
            lines.append(indent + "// " + paragraph)
        else:
            lines.extend(
                indent + "// " + x
                for x in textwrap.wrap(
                    paragraph, DOC_WIDTH, break_long_words=False, break_on_hyphens=False
                )
            )
    return "\n".join(lines)


def _package_names(result, templates=True):
    """The names the package declares at its top level, with a name it declares twice listed
    twice"""
    names = list(GENERATED_TYPE_NAMES)
    if result["is_runtime"]:
        names.extend(RUNTIME_ERROR_TYPES)
    for key in ("classes", "enums", "structs", "type_codecs", "option_interfaces"):
        names.extend(x["name"] for x in result[key])
    names.extend(v["name"] for x in result["enums"] for v in x["values"])
    names.extend(x["type"] for x in result["exceptions"])
    for m in result["static_members"]:
        names.append(m["owner"] + m["name"])
        if m["streamable"]:
            names.append(m["owner"] + m["call"])
    for cls in result["bound_classes"]:
        names.extend(("Bind" + cls["name"], cls["name"] + "Bound"))
    for x in result["option_types"]:
        names.extend((x["type_name"], x["function"]))
    if templates:
        names.extend(m["template"] for m in result["members"])
    return names


class GoGenerator(Generator[GoLanguage]):
    language = GoLanguage()

    def __init__(self, macro_template, service, definitions, includes=None):
        super().__init__(macro_template, service, definitions, includes)
        self.language = GoLanguage(service)
        # The codecs of the composite types the package uses, by variable name
        self._codecs = {}
        self._imports = set()
        # The standard library packages the package imports, beside context
        self._std_imports = set()
        # The helpers the Compare methods of the structures call
        self._order_helpers = set()
        # The structures of the service with a Compare method
        self._orderable_structs = set()

    # Types

    # The shared context keeps each type as it is, for go_type and codec to name it once the
    # member that uses it is known to be generated
    def parse_parameter_type(self, typ):
        return typ

    def parse_return_type(self, typ):
        return typ

    def go_type(self, typ):
        self._use(typ)
        return self.language.parse_type(typ)

    def import_path(self, service):
        """The import path of a service's package. An include gives it as an import path or as
        the path of its file in the client's module."""
        include = self._includes.get(service)
        if include is None:
            return import_path(service)
        if include.endswith(".go"):
            directory = include.rpartition("/")[0]
            return MODULE + "/" + directory if directory else MODULE
        return include

    def _use(self, typ):
        """Record the imports a type needs"""
        service = getattr(typ.protobuf_type, "service", "")
        if service:
            self._import_service(service)
        for value_type in getattr(typ, "value_types", []) or []:
            self._use(value_type)
        for attr in ("value_type", "key_type"):
            if hasattr(typ, attr):
                self._use(getattr(typ, attr))

    def codec(self, typ):
        """The codec of a type: the codec of a value type or a type of a service, or a
        variable the package declares for a composite type"""
        self._use(typ)
        expression = self._codec(typ)
        if "(" not in expression:
            return expression
        name = "codec" + self._codec_key(typ)
        self._codecs[name] = expression
        return name

    def _comparable(self, typ, pointer=None):
        """Whether Go's == compares two values of a type as kRPC does. A pointer compares
        addresses, and an object or a structure has an Equal method."""
        if is_pointer(typ) if pointer is None else pointer:
            return False
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code != Type.BYTES
        if isinstance(typ, EnumerationType):
            return True
        if isinstance(typ, TupleType):
            return all(self._comparable(t) for t in typ.value_types)
        return False

    def equal(self, typ, a, b, pointer=None):
        """An expression comparing two values of a type for equality"""
        if pointer is None:
            pointer = is_pointer(typ)
        if pointer:
            return "(%s == nil) == (%s == nil) && (%s == nil || %s)" % (
                a,
                b,
                a,
                self.equal(typ, "(*%s)" % a, "(*%s)" % b, False),
            )
        if self._comparable(typ, pointer):
            return "%s == %s" % (a, b)
        if isinstance(typ, (ClassType, StructType)):
            return "%s.Equal(%s)" % (a, b)
        if isinstance(typ, ValueType):
            self._std_imports.add("bytes")
            return "bytes.Equal(%s, %s)" % (a, b)
        if isinstance(typ, TupleType):
            if self.language.array_item_type(typ) is not None:
                self._std_imports.add("slices")
                return "slices.EqualFunc(%s[:], %s[:], %s)" % (
                    a,
                    b,
                    self._equal_func(typ.value_types[0]),
                )
            return "(%s)" % " && ".join(
                self.equal(t, "%s.V%d" % (a, i), "%s.V%d" % (b, i))
                for i, t in enumerate(typ.value_types)
            )
        if isinstance(typ, ListType):
            self._std_imports.add("slices")
            if self._comparable(typ.value_type):
                return "slices.Equal(%s, %s)" % (a, b)
            return "slices.EqualFunc(%s, %s, %s)" % (
                a,
                b,
                self._equal_func(typ.value_type),
            )
        self._std_imports.add("maps")
        if isinstance(typ, SetType) or self._comparable(typ.value_type):
            return "maps.Equal(%s, %s)" % (a, b)
        return "maps.EqualFunc(%s, %s, %s)" % (
            a,
            b,
            self._equal_func(typ.value_type),
        )

    def _ordered(self, typ):
        """Whether cmp.Compare orders two values of a type: a number, a string or an
        enumeration"""
        if isinstance(typ, EnumerationType):
            return True
        return isinstance(typ, ValueType) and typ.protobuf_type.code not in (
            Type.BOOL,
            Type.BYTES,
        )

    def order(self, typ, a, b, pointer=None):
        """An expression ordering two values of a type, as cmp.Compare does, or None for a
        type with no order. A set, a dictionary and a structure of another service have
        none. Null orders first."""
        if pointer is None:
            pointer = is_pointer(typ)
        if pointer:
            func = self._order_func(typ, False)
            if func is None:
                return None
            self._order_helpers.add("compareNullable")
            return "compareNullable(%s, %s, %s)" % (a, b, func)
        if self._ordered(typ):
            self._std_imports.add("cmp")
            return "cmp.Compare(%s, %s)" % (a, b)
        if isinstance(typ, ValueType):
            if typ.protobuf_type.code == Type.BOOL:
                self._order_helpers.add("compareBool")
                return "compareBool(%s, %s)" % (a, b)
            self._std_imports.add("bytes")
            return "bytes.Compare(%s, %s)" % (a, b)
        if isinstance(typ, ClassType):
            return "%s.Compare(%s)" % (a, b)
        if isinstance(typ, StructType):
            if (
                typ.protobuf_type.service != self.service_name
                or typ.protobuf_type.name not in self._orderable_structs
            ):
                return None
            return "%s.Compare(%s)" % (a, b)
        if isinstance(typ, TupleType):
            if self.language.array_item_type(typ) is not None:
                return self._order_sequence(typ.value_types[0], a + "[:]", b + "[:]")
            orders = [
                self.order(t, "%s.V%d" % (a, i), "%s.V%d" % (b, i))
                for i, t in enumerate(typ.value_types)
            ]
            if None in orders:
                return None
            self._std_imports.add("cmp")
            return "cmp.Or(%s)" % ", ".join(orders)
        if isinstance(typ, ListType):
            return self._order_sequence(typ.value_type, a, b)
        return None

    def _order_sequence(self, item, a, b):
        """An expression ordering two slices item by item, or None for items with no
        order"""
        self._std_imports.add("slices")
        if self._ordered(item) and not is_pointer(item):
            return "slices.Compare(%s, %s)" % (a, b)
        func = self._order_func(item)
        if func is None:
            return None
        return "slices.CompareFunc(%s, %s, %s)" % (a, b, func)

    def _order_func(self, typ, pointer=None):
        """A function ordering two values of a type, or None for a type with no order"""
        go_type = self.go_type(typ)
        if pointer is False:
            go_type = self.language.value_type(typ)
        if self._ordered(typ):
            self._std_imports.add("cmp")
            return "cmp.Compare[%s]" % go_type
        order = self.order(typ, "u", "v", pointer)
        if order is None:
            return None
        return "func(u, v %s) int { return %s }" % (go_type, order)

    def _orderable(self, structs):
        """The names of the structures of the service whose fields each have an order, as a
        field can hold another structure of the service"""
        imports, helpers = set(self._std_imports), set(self._order_helpers)
        self._orderable_structs = set()
        while True:
            found = {
                name
                for name, struct in structs.items()
                if all(
                    self.order(f["krpc_type"], "a", "b") is not None
                    for f in struct["fields"]
                )
            }
            if found == self._orderable_structs:
                self._std_imports, self._order_helpers = imports, helpers
                return found
            self._orderable_structs = found

    def _struct_order(self, name, struct):
        """The expression a structure's Compare method returns, or None for a structure
        with no order"""
        if name not in self._orderable_structs:
            return None
        orders = []
        for f in struct["fields"]:
            order = self.order(
                f["krpc_type"], "x." + f["remote_name"], "other." + f["remote_name"]
            )
            assert order is not None
            orders.append(order)
        if not orders:
            return "0"
        self._std_imports.add("cmp")
        return "cmp.Or(\n\t\t%s,\n\t)" % ",\n\t\t".join(orders)

    def _equal_func(self, typ):
        """A function comparing two values of a type for equality"""
        go_type = self.go_type(typ)
        return "func(u, v %s) bool { return %s }" % (go_type, self.equal(typ, "u", "v"))

    def _qualified_codec(self, service, name):
        """The exported codec of a class, enumeration or structure"""
        self._import_service(service)
        return self.language.qualified(service, codec_name(name), escape=False)

    def _codec(self, typ):
        rt = self.language.runtime
        if isinstance(typ, ValueType):
            codec = rt(GoLanguage.codec_map[typ.protobuf_type.code])
        elif isinstance(typ, CallType):
            codec = rt("ProcedureCodec")
        elif isinstance(typ, (ClassType, EnumerationType, StructType)):
            codec = self._qualified_codec(
                typ.protobuf_type.service, typ.protobuf_type.name
            )
        elif isinstance(typ, ListType):
            codec = "%s(%s)" % (rt("List"), self.codec(typ.value_type))
        elif isinstance(typ, SetType):
            codec = "%s(%s)" % (rt("Set"), self.codec(typ.value_type))
        elif isinstance(typ, DictionaryType):
            codec = "%s(%s, %s)" % (
                rt("Dictionary"),
                self.codec(typ.key_type),
                self.codec(typ.value_type),
            )
        elif isinstance(typ, TupleType):
            array = self.language.array_type(typ)
            if array is not None:
                codec = "%s[%s](%s)" % (
                    rt("Array"),
                    array,
                    self.codec(typ.value_types[0]),
                )
            else:
                codec = "%s(%s)" % (
                    rt("Tuple%dCodec" % len(typ.value_types)),
                    ", ".join(self.codec(t) for t in typ.value_types),
                )
        else:
            raise Unsupported()
        if not typ.nullable:
            return codec
        if isinstance(typ, ClassType):
            return "%s(%s)" % (rt("NullableClass"), codec)
        return "%s(%s)" % (rt("Nullable"), codec)

    @staticmethod
    def _codec_key(typ):
        """A name for a type, unique among the types of a package"""
        key = ""
        if typ.nullable:
            key = "Nullable"
        if isinstance(typ, ValueType):
            return key + GoLanguage.codec_map[typ.protobuf_type.code]
        if isinstance(typ, CallType):
            return key + "Procedure"
        if isinstance(typ, (ClassType, EnumerationType, StructType)):
            return key + typ.protobuf_type.service + typ.protobuf_type.name
        if isinstance(typ, TupleType):
            items = typ.value_types
            return (
                key
                + "Tuple%d" % len(items)
                + "".join(map(GoGenerator._codec_key, items))
            )
        if isinstance(typ, DictionaryType):
            items = [typ.key_type, typ.value_type]
        else:
            items = [typ.value_type]
        name = type(typ).__name__.removesuffix("Type")
        return key + name + "".join(map(GoGenerator._codec_key, items))

    def _type_codecs(self, context):
        """The exported codec of each class, enumeration and structure of the service, and
        the fields of each structure's codec, which the package sets as it initializes"""
        rt = self.language.runtime
        codecs = []
        struct_fields = []
        for name in context["classes"]:
            codecs.append((name, self.class_codec(self._service, name)))
        for name, enum in context["enumerations"].items():
            go_type = type_name(name)
            if enum["flags"]:
                values = [str(enum["mask"])]
                codec = rt("Flags")
            else:
                values = [str(x["value"]) for x in enum["values"]]
                codec = rt("Enum")
            codec = '%s[%s]("%s", "%s", %s)' % (
                codec,
                go_type,
                self._service,
                name,
                ", ".join(values),
            )
            codecs.append((name, codec))
        for name, struct in context["structs"].items():
            go_type = type_name(name)
            for field in struct["fields"]:
                self.language.check_struct_field(name, field["remote_name"])
            fields = [
                "%s(%s, func(x *%s) *%s { return &x.%s }),"
                % (
                    rt("Field"),
                    self.codec(field["krpc_type"]),
                    go_type,
                    self.go_type(field["krpc_type"]),
                    field["remote_name"],
                )
                for field in struct["fields"]
            ]
            codec = '%s[%s]("%s", "%s")' % (rt("Struct"), go_type, self._service, name)
            codecs.append((name, codec))
            struct_fields.append({"codec": codec_name(name), "fields": fields})
        type_codecs = [
            {"name": codec_name(name), "type": type_name(name), "codec": codec}
            for name, codec in sorted(codecs)
        ]
        return type_codecs, struct_fields

    def class_codec(self, service, name):
        """A call of the runtime's Class, with the class's names and ids, the codec of its base,
        and the function that puts an object in a value of the class"""
        rt = self.language.runtime
        go_type = self.language.qualified(service, name)
        definitions = self._definitions.services[service]
        base = self.class_base(service, name)
        return '%s("%s", "%s", %d, %d, %s, func(o %s) %s { return %s })' % (
            rt("Class"),
            service,
            name,
            definitions["id"],
            definitions["classes"][name]["id"],
            "nil" if base is None else self._qualified_codec(*base),
            rt("Object"),
            go_type,
            self.object_literal(service, name, "o"),
        )

    def object_literal(self, service, name, value):
        """A value of a class that holds an Object, built through each base class it embeds"""
        expression = value
        field = "Object"
        classes = [(service, name), *self.class_ancestors(service, name)]
        for cls in reversed(classes):
            self._import_service(cls[0])
            expression = "%s{%s: %s}" % (
                self.language.qualified(*cls),
                field,
                expression,
            )
            field = type_name(cls[1])
        return expression

    def _import_service(self, service):
        """Record the import of the package of a service whose names the package uses"""
        if service != self._service:
            self._imports.add(self.import_path(service))

    def _base_type(self, service, name):
        """The type of a base class, which a class embeds"""
        self._import_service(service)
        return self.language.qualified(service, name)

    # Documentation

    def parse_documentation(self, documentation):
        return GoDocParser(self.parse_cref, self.language).parse(documentation)

    def format_cref(self, target):
        prefix = (
            ""
            if target.service == self._service
            else package_name(target.service) + "."
        )
        if target.kind == crefs.SERVICE:
            return "[%sService]" % prefix
        if target.kind == crefs.EXCEPTION:
            return "[%s%s]" % (prefix, exception_type_name(target.type))
        if target.kind in (crefs.CLASS, crefs.ENUMERATION, crefs.STRUCT):
            return "[%s%s]" % (prefix, type_name(target.type))
        if target.kind == crefs.ENUMERATION_VALUE:
            return "[%s%s]" % (prefix, enum_constant(target.type, target.member))
        setter = "" if target.getter else "Set"
        if target.kind == crefs.PROCEDURE:
            path = member_path("service", None, target.member)
        elif target.kind == crefs.PROPERTY:
            path = member_path("service", None, setter + target.member)
        elif target.kind == crefs.CLASS_STATIC_METHOD:
            path = member_path("static", target.type, target.member)
        elif target.kind == crefs.CLASS_PROPERTY:
            path = member_path("method", target.type, setter + target.member)
        else:
            name = self.language.class_member_name(target.member)
            path = member_path("method", target.type, name)
        return "[%s%s]" % (prefix, path)

    def _doc(self, info, extra=""):
        """The doc comment of a definition in the context, with its deprecation"""
        text = info["documentation"]
        if extra:
            text = (text + "\n\n" + extra) if text else extra
        if info.get("deprecated"):
            text += "\n\n" + _deprecation(info)
        return text

    # Context

    def parse_context(self, context):
        # Each class embeds its base, or the runtime's Object, which carries the members the
        # class inherits
        self.derive_class_bases(
            context, self._base_type, self.language.runtime("Object")
        )
        context["classes"] = self.ordered_classes(context["classes"], self._service)
        members = self.members(context)
        enums = [
            {
                "name": type_name(name),
                "doc": _comment(self._doc(enum)),
                "values": [
                    {
                        "name": enum_constant(name, value["remote_name"]),
                        "value": value["value"],
                        "doc": _comment(self._doc(value), "\t"),
                    }
                    for value in enum["values"]
                ],
                "names": _enum_names(name, enum),
            }
            for name, enum in context["enumerations"].items()
        ]
        if enums:
            self._std_imports.add("strconv")
        self._orderable_structs = self._orderable(context["structs"])
        structs = [
            {
                "name": type_name(name),
                "doc": _comment(self._doc(struct)),
                "fields": [
                    {
                        "name": field["remote_name"],
                        "type": self.go_type(field["krpc_type"]),
                        "doc": _comment(self._doc(field), "\t"),
                    }
                    for field in struct["fields"]
                ],
                "equal": " &&\n\t\t".join(
                    self.equal(
                        field["krpc_type"],
                        "x." + field["remote_name"],
                        "other." + field["remote_name"],
                    )
                    for field in struct["fields"]
                )
                or "true",
                "compare": self._struct_order(name, struct),
            }
            for name, struct in context["structs"].items()
        ]
        by_owner = collections.defaultdict(list)
        for m in members:
            by_owner[(m["owner"], m["kind"])].append(m)
        classes = [
            {
                "name": type_name(name),
                "base": cls["base_spec"],
                "doc": _comment(self._doc(cls)),
                "members": by_owner[(name, "method")],
                "statics": by_owner[(name, "static")],
            }
            for name, cls in context["classes"].items()
        ]
        service = {
            "documentation": context["service_documentation"],
            "deprecated": context["service_deprecated"],
            "deprecated_reason": context["service_deprecated_reason"],
        }
        type_codecs, struct_fields = self._type_codecs(context)
        result = {
            "service_name": self._service,
            "package": package_name(self._service),
            "is_runtime": self._service == RUNTIME_SERVICE,
            "rt": self.language.runtime(""),
            "service_doc": _comment(self._doc(service)),
            "service_deprecation": _deprecation_comment(service),
            "enums": enums,
            "structs": structs,
            "classes": classes,
            "service_members": [m for m in members if m["owner"] is None],
            "static_members": [m for m in members if m["kind"] == "static"],
            "bound_classes": [x for x in classes if x["statics"]],
            "type_codecs": type_codecs,
            "struct_fields": struct_fields,
            "exceptions": [
                {
                    "name": name,
                    "type": exception_type_name(name),
                    "doc": _comment(self._doc(exception)),
                }
                for name, exception in context["exceptions"].items()
                if exception["alias"] is None
            ],
        }
        # Every member the stubs declare, which the testee's dispatch looks up
        result["members"] = members
        result.update(self._options(members))
        self._templates(members, result)
        self._check_names(result)
        result["codecs"] = sorted(self._codecs.items())
        imports = set(self._imports)
        if not result["is_runtime"]:
            imports.add(import_path(RUNTIME_SERVICE))
        result["imports"] = sorted(imports)
        result["std_imports"] = sorted(self._std_imports | {"context"})
        result["order_helpers"] = sorted(self._order_helpers)
        return result

    @staticmethod
    def _check_names(result):
        """Fails for two declarations of the package with one name, which do not compile. The
        names come from the server's, and a doc link names each with no escape."""
        seen = set()
        for name in _package_names(result):
            if name in seen:
                raise RuntimeError("the package declares %s twice" % name)
            seen.add(name)

    def members(self, context):
        """The members the package generates, one per procedure, in the order of their
        procedures, each with the names of its options"""
        entries = []
        for info in context["procedures"].values():
            entries.append(("service", None, info["procedure"]["member"], info))
        for info in context["properties"].values():
            entries.extend(self._accessors(None, info))
        for cls, info in context["classes"].items():
            for method in info["methods"].values():
                entries.append(
                    (
                        "method",
                        cls,
                        method["procedure"]["member"],
                        method,
                    )
                )
            for method in info["static_methods"].values():
                entries.append(
                    (
                        "static",
                        cls,
                        method["procedure"]["member"],
                        method,
                    )
                )
            for prop in info["properties"].values():
                entries.extend(self._accessors(cls, prop))
        members = []
        for kind, owner, name, info in sorted(
            entries, key=lambda x: x[3]["remote_name"]
        ):
            try:
                members.append(self._stub_member(kind, owner, name, info))
            except Unsupported:
                continue
        self._option_names(members)
        # The stream helper of a member, FooCall beside Foo. One named as another member of
        # its scope takes an underscore, as in Foo_Call. The scope of a method includes the
        # methods of the class's bases, and of the classes derived from it.
        scopes = {}
        for m in members:
            scopes.setdefault((m["kind"], m["owner"]), set()).add(m["name"])
        for (kind, owner), scope in scopes.items():
            if kind == "method":
                scope |= self.helper_scope(self._service, owner)
        for m in members:
            call = m["name"] + "Call"
            if call in scopes[(m["kind"], m["owner"])]:
                call = m["name"] + "_Call"
            m["call"] = call
        return members

    def helper_scope_name(self, kind, member):
        name = member
        if kind == "setter":
            name = "Set" + name
        return self.language.class_member_name(name)

    @staticmethod
    def _accessors(owner, prop):
        """The members of a property: its getter, and its setter, named Set<Name>"""
        kind = "method" if owner else "service"
        entries = []
        if prop["getter"]:
            getter = prop["getter"]
            entries.append(
                (
                    kind,
                    owner,
                    getter["procedure"]["member"],
                    dict(getter, documentation=prop["documentation"]),
                )
            )
        if prop["setter"]:
            setter = prop["setter"]
            entries.append(
                (
                    kind,
                    owner,
                    "Set" + setter["procedure"]["member"],
                    dict(setter, documentation=prop["setter_documentation"]),
                )
            )
        return entries

    def _stub_member(self, kind, owner, name, info):
        procedure = info["procedure"]
        remote_name = info["remote_name"]
        if kind == "method":
            base = self.class_base(self._service, owner)
            self.language.check_class_member(
                owner, name, None if base is None else type_name(base[1])
            )
            name = self.language.class_member_name(name)
        parameters = self.generate_context_parameters(remote_name, procedure)
        return_type = self.get_return_type(procedure)
        # A member with a type the client has no form for is left out, before its types
        # add imports and codecs to the package
        for typ in [p["type"] for p in parameters] + [return_type]:
            self.language.parse_type(typ)
        # The instance is the receiver, and the other parameters are required arguments or
        # options
        first = 1 if kind == "method" else 0
        receiver = next(
            x for x in ("x", "obj", "self_") if x not in (p["name"] for p in parameters)
        )
        args = []
        if kind == "method":
            args.append(
                {
                    "position": 0,
                    "codec": self.codec(parameters[0]["type"]),
                    "name": receiver,
                }
            )
        params = []
        options = []
        for i, parameter in enumerate(parameters[first:], first):
            typ = parameter["type"]
            if "default_value" in parameter:
                options.append(
                    {
                        "name": procedure["parameters"][i]["name"],
                        "position": i,
                        "type": self.go_type(typ),
                        "codec": self.codec(typ),
                        "default": parameter["default_value"],
                    }
                )
            else:
                params.append({"name": parameter["name"], "type": self.go_type(typ)})
                args.append(
                    {"position": i, "codec": self.codec(typ), "name": parameter["name"]}
                )
        member = {
            "kind": kind,
            "owner": owner,
            "name": name,
            "procedure": remote_name,
            "receiver": receiver,
            "params": params,
            "args": args,
            "options": options,
            "interface": None,
            "method": None,
            "info": dict(
                info,
                deprecated=procedure.get("deprecated", False),
                deprecated_reason=self.parse_deprecation_reason(
                    procedure.get("deprecated_reason", "")
                ),
            ),
            "return_type": self.go_type(return_type) if return_type else None,
            "event": isinstance(return_type, EventType),
            "codec": (
                self.codec(return_type)
                if return_type and not isinstance(return_type, EventType)
                else None
            ),
            # A streamed member has a Call form, which builds the call for a stream
            "streamable": is_streamed(return_type),
        }
        if options:
            member["interface"] = option_interface(owner, name)
            member["method"] = lower_camel_case((owner or "") + name) + "Arg"
        return member

    @staticmethod
    def _templates(members, context):
        """The call template of each member, a package function, as it names no object. One
        named as another name of the package, or as another template, takes an underscore, as in
        Foo_CallTemplate."""
        taken = set(_package_names(context, templates=False))
        for m in members:
            prefix = (m["owner"] or "") + m["name"]
            m["template"] = prefix + "CallTemplate"
            while m["template"] in taken:
                prefix += "_"
                m["template"] = prefix + "CallTemplate"
            taken.add(m["template"])

    @staticmethod
    def _option_names(members):
        """Names the option function of each option"""
        functions = option_functions(
            [
                (m["owner"], m["name"], o["name"], o["type"])
                for m in members
                for o in m["options"]
            ]
        )
        for member in members:
            for option in member["options"]:
                option["function"] = functions[
                    (member["owner"], member["name"], option["name"])
                ]

    def _options(self, members):
        """The option types, one per option function, and the option interface of each
        member. Writes each member's doc."""
        types = {}
        interface_names = {m["interface"] for m in members if m["interface"]}
        for member in members:
            extra = ""
            if member["options"]:
                extra = "Options:\n\n" + _list(
                    "[%s], which defaults to %s" % (o["function"], o["default"])
                    for o in member["options"]
                )
            member["doc"] = _comment(self._doc(member["info"], extra))
            # The deprecation paragraph of the comments of the member's Call and template forms
            member["deprecation"] = _deprecation_comment(member["info"])
            for option in member["options"]:
                option_type = types.setdefault(
                    option["function"],
                    {
                        "type_name": option_type_name(
                            option["function"], interface_names
                        ),
                        "function": option["function"],
                        "go_type": option["type"],
                        "implements": [],
                        "members": [],
                    },
                )
                option_type["members"].append(_member_ref(member))
                option_type["implements"].append(
                    {
                        "method": member["method"],
                        "position": option["position"],
                        "codec": option["codec"],
                    }
                )
        interfaces = [
            {
                "name": m["interface"],
                "method": m["method"],
                "doc": _comment(
                    "%s is an optional argument of %s:\n\n%s"
                    % (
                        m["interface"],
                        _member_ref(m),
                        _list("[%s]" % o["function"] for o in m["options"]),
                    )
                ),
            }
            for m in members
            if m["interface"]
        ]
        for option_type in types.values():
            option_type["doc"] = _comment(
                "%s passes an optional argument, in place of its default, to:\n\n%s"
                % (option_type["function"], _list(option_type["members"]))
            )
        return {
            "option_types": [types[k] for k in sorted(types)],
            "option_interfaces": interfaces,
        }


def _member_ref(member):
    """The doc link of a member"""
    return "[%s]" % member_path(member["kind"], member["owner"], member["name"])


def _list(items):
    """The lines of a list in a doc comment"""
    return "\n".join("  - " + x for x in items)


def _enum_names(name, enum):
    """The constant and name of each value of an enumeration, the first where two names share
    a value"""
    names = {}
    for value in enum["values"]:
        names.setdefault(
            value["value"],
            (enum_constant(name, value["remote_name"]), value["remote_name"]),
        )
    return list(names.values())


def _flat(text):
    return re.sub(r"\s*\n\s*", " ", text or "")


class GoDocParser(DocParser):
    """Converts documentation to the text of a Go doc comment"""

    def __init__(self, parse_cref, language):
        super().__init__(parse_cref)
        self.language = language

    def parse_node(self, node, indent=0):
        # The text of an element runs over lines indented for the XML
        content = _flat(node.text)
        for child in node:
            content += self.inner_parse_node(child) + _flat(child.tail)
        return content

    def parse_summary(self, node):
        return self.parse_node(node).strip()

    def parse_remarks(self, node):
        return "\n\n" + self.parse_node(node).strip()

    def parse_param(self, node):
        return ""

    def parse_returns(self, node):
        return ""

    def parse_paramref(self, node):
        return self.language.parse_parameter_name(node.attrib["name"])

    @staticmethod
    def parse_a(node):
        return "%s (%s)" % (" ".join((node.text or "").split()), node.attrib["href"])

    @staticmethod
    def parse_c(node):
        return node.text or ""

    def parse_list(self, node):
        lines = ["  - " + self.parse_node(item[0]).strip() for item in node]
        return "\n\n" + "\n".join(lines) + "\n\n"
