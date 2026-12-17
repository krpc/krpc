import collections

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
from krpc.utils import snake_case

from ..lang.cnano import CnanoLanguage, enum_value_macro
from ..utils import as_type
from . import crefs
from .docparser import DocParser
from .generator import Generator, inherit_deprecation


class CnanoGenerator(Generator[CnanoLanguage]):
    language = CnanoLanguage()
    includes_services = True

    def __init__(self, macro_template, service, definitions, includes=None):
        super().__init__(macro_template, service, definitions, includes)
        self._collection_types = set()

    def parse_name(self, name):
        if name in self.language.keywords:
            return "%s_" % name
        return name

    def parse_type(self, typ):
        """The C type of a value at a slot. A slot carries its null out of band, so the type
        there is named without its nullability."""
        return self._parse_type(typ)

    def parse_type_at_position(self, typ):
        """The C type of a value at a position inside another value. A value is stored by
        value, so there is nowhere to put a null: a position that can hold one takes a
        generated type of its own, holding the value beside a bool saying whether it is
        there."""
        value_type = self._parse_type(typ, in_collection=True)
        if not typ.nullable:
            return value_type
        name = "nullable_%s" % value_type["name"]
        return {
            "kind": "nullable",
            "name": name,
            "nullable": True,
            "is_class": False,
            "ctype": "krpc_%s_t" % name,
            "cvtype": "krpc_%s_t *" % name,
            "ccvtype": "const krpc_%s_t *" % name,
            "getval": "",
            "getptr": "",
            "structgetval": "&",
            "structgetptr": "&",
            "removeconst": "(krpc_%s_t*)" % name,
            "free": "krpc_free_%s" % name,
            "holds_heap": value_type["holds_heap"],
            "value_type": value_type,
        }

    def _parse_type(self, typ, in_collection=False):
        ptr = True
        self._collection_types.add(typ)
        if isinstance(typ, ValueType):
            ctype = self.language.type_map[typ.protobuf_type.code]
            ptr = False
        elif isinstance(typ, EventType):
            ctype = self.language.type_map[Type.UINT64]
            ptr = False
        elif isinstance(typ, CallType):
            ctype = "krpc_schema_ProcedureCall"
        elif isinstance(typ, ListType):
            ctype = "krpc_list_%s_t" % self.parse_type_name_at_position(typ.value_type)
        elif isinstance(typ, SetType):
            ctype = "krpc_set_%s_t" % self.parse_type_name_at_position(typ.value_type)
        elif isinstance(typ, DictionaryType):
            ctype = "krpc_dictionary_%s_%s_t" % (
                self.parse_type_name_at_position(typ.key_type),
                self.parse_type_name_at_position(typ.value_type),
            )
        elif isinstance(typ, TupleType):
            ctype = "krpc_tuple_%s_t" % "_".join(
                self.parse_type_name_at_position(t) for t in typ.value_types
            )
        elif isinstance(typ, StructType):
            ctype = "krpc_%s_%s_t" % (
                typ.protobuf_type.service,
                typ.protobuf_type.name,
            )
        elif isinstance(typ, (ClassType, EnumerationType)):
            if in_collection:
                if isinstance(typ, ClassType):
                    ctype = "krpc_object_t"
                else:
                    ctype = "krpc_enum_t"
            else:
                ctype = "krpc_%s_%s_t" % (
                    typ.protobuf_type.service,
                    typ.protobuf_type.name,
                )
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
        #  nullable - whether the slot or position holding the value can be null
        #  is_class - whether the value is an instance of a class
        #  free - the function that empties a value, or None for a scalar, which is zeroed
        #  holds_heap - whether a value can hold heap memory, which its free releases
        return {
            "name": self.parse_type_name(typ),
            "nullable": typ.nullable,
            "is_class": isinstance(typ, ClassType),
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
            "free": self.parse_free(typ),
            "holds_heap": self.holds_heap(typ),
        }

    def parse_free(self, typ):
        scalar = isinstance(typ, (ValueType, ClassType, EnumerationType, EventType))
        if scalar and not self.holds_heap(typ):
            return None
        return "krpc_free_%s" % self.parse_type_name(typ)

    @classmethod
    def holds_heap(cls, typ):
        """Whether a value of the type can hold heap memory, which a free releases"""
        if isinstance(typ, ValueType):
            return typ.protobuf_type.code in (Type.STRING, Type.BYTES)
        if isinstance(typ, (ListType, SetType, DictionaryType)):
            return True
        if isinstance(typ, TupleType):
            return any(cls.holds_heap(t) for t in typ.value_types)
        if isinstance(typ, StructType):
            return any(cls.holds_heap(t) for t in typ.field_types)
        return False

    def parse_collection_type(self, typ):
        # A structure carries the values of its fields in order, which is the same encoding as
        # a tuple of those values, so both are generated as a C struct holding one member per
        # value. The members of a tuple are named for their position; those of a structure are
        # named for the field they carry.
        result = self.parse_type(typ)
        if isinstance(typ, TupleType):
            members = [self.parse_type_at_position(t) for t in typ.value_types]
            for i, member in enumerate(members):
                member["member"] = "e%d" % i
            result.update({"kind": "tuple", "value_types": members})
        elif isinstance(typ, StructType):
            # The codec is generated in every header that uses the structure, from its fields
            if not typ.has_fields:
                service = typ.protobuf_type.service
                raise RuntimeError(
                    "%s uses the struct %s.%s, but the definitions for service %s were "
                    "not provided"
                    % (self.service_name, service, typ.protobuf_type.name, service)
                )
            members = [self.parse_type_at_position(t) for t in typ.field_types]
            for name, member in zip(typ.field_names, members):
                member["member"] = self.parse_name(snake_case(name))
            result.update({"kind": "struct", "value_types": members})
            self.add_struct_deprecation(typ, result)
        elif isinstance(typ, (ListType, SetType)):
            result.update(
                {
                    "kind": "list" if isinstance(typ, ListType) else "set",
                    "value_type": self.parse_type_at_position(typ.value_type),
                }
            )
        elif isinstance(typ, DictionaryType):
            result.update(
                {
                    "kind": "dictionary",
                    "key_type": self.parse_type_at_position(typ.key_type),
                    "value_type": self.parse_type_at_position(typ.value_type),
                }
            )
        else:
            raise RuntimeError("Unknown type " + str(typ))
        return result

    @staticmethod
    def nullable_types_in(collection_type):
        """The generated types the given one holds at a position that can hold null, which
        are declared before it"""
        members = collection_type.get("value_types", [])
        for key in ("key_type", "value_type"):
            if key in collection_type:
                members = members + [collection_type[key]]
        return [x for x in members if x.get("kind") == "nullable"]

    def parse_type_name_at_position(self, typ):
        name = self.parse_type_name(typ)
        return "nullable_%s" % name if typ.nullable else name

    def parse_type_name(self, typ):
        if isinstance(typ, ValueType):
            return self.language.type_name_map[typ.protobuf_type.code]
        if isinstance(typ, EventType):
            return self.language.type_name_map[Type.UINT64]
        if isinstance(typ, CallType):
            return "message_ProcedureCall"
        if isinstance(typ, ListType):
            return "list_%s" % self.parse_type_name_at_position(typ.value_type)
        if isinstance(typ, SetType):
            return "set_%s" % self.parse_type_name_at_position(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "dictionary_%s_%s" % (
                self.parse_type_name_at_position(typ.key_type),
                self.parse_type_name_at_position(typ.value_type),
            )
        if isinstance(typ, TupleType):
            return "tuple_%s" % "_".join(
                self.parse_type_name_at_position(t) for t in typ.value_types
            )
        if isinstance(typ, StructType):
            return "%s_%s" % (typ.protobuf_type.service, typ.protobuf_type.name)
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

    def generate_context_parameters(self, name, procedure):
        parameters = super().generate_context_parameters(name, procedure)
        for parameter, info in zip(parameters, procedure["parameters"]):
            typ = as_type(self.types, info["type"])
            if not typ.nullable:
                continue
            if isinstance(typ, ClassType):
                parameter["null_check"] = "%s == KRPC_NULL" % parameter["name"]
            else:
                parameter["null_check"] = "%s == NULL" % parameter["name"]
                if self.language.passes_null_by_pointer(typ):
                    ctype = parameter["type"]["ctype"]
                    parameter["type"]["ccvtype"] = "const %s *" % ctype
                    parameter["type"]["getptr"] = ""
        return parameters

    def add_struct_deprecation(self, typ, info):
        """Add the deprecation of a structure and its fields, as the header of each service
        that uses the structure declares it, whichever service defines it."""
        service = typ.protobuf_type.service
        defs = inherit_deprecation(self._definitions.services[service])
        struct = defs["structs"][typ.protobuf_type.name]
        info["deprecated"] = struct.get("deprecated", False)
        info["deprecated_reason"] = self.parse_deprecation_reason(
            struct.get("deprecated_reason", "")
        )
        for member, field in zip(info["value_types"], struct["fields"]):
            member["deprecated"] = field.get("deprecated", False)
            member["deprecated_reason"] = self.parse_deprecation_reason(
                field.get("deprecated_reason", "")
            )

    def parse_default_value(self, value, typ):
        # No default arguments in C
        return None

    def parse_documentation(self, documentation):
        documentation = CNanoDocParser(self.parse_cref).parse(documentation)
        if documentation == "":
            return ""
        lines = ["/**"] + [" * " + line for line in documentation.split("\n")] + [" */"]
        return "\n".join(line.rstrip() for line in lines)

    def format_cref(self, target):
        if target.kind == crefs.SERVICE:
            return target.service
        # An exception has no C type, so it is named by the macro of its ids, which Doxygen
        # links only when written with a #
        if target.kind == crefs.EXCEPTION:
            return "#KRPC_EXCEPTION_" + (target.service + "_" + target.type).upper()
        name = "krpc_" + target.service
        if target.type is not None:
            name += "_" + target.type
        if target.member is None:
            return name + "_t"
        # Doxygen links a global enumeration value only when it is written with a #
        if target.kind == crefs.ENUMERATION_VALUE:
            value = self.language.parse_enum_value_name(target.member)
            return "#" + enum_value_macro(target.service, target.type, value)
        if target.kind == crefs.STRUCT_FIELD:
            return name + "_t." + self.parse_name(snake_case(target.member))
        setter = "" if target.getter else "set_"
        return name + "_" + setter + target.member + "()"

    @staticmethod
    def add_param_docs(info, instance=None, value="The value returned."):
        """Document the parameters a function takes ahead of those of the procedure, in the
        order the function declares them, where its documentation documents any parameters"""
        lines = info["documentation"].split("\n")
        starts = [i for i, line in enumerate(lines) if line.startswith(" * @param ")]
        if not starts:
            return
        # Each parameter's tag runs to the next tag, or to the closing ' */'
        ends = starts[1:] + [len(lines) - 1]
        params = [lines[start:end] for start, end in zip(starts, ends)]
        returns = [p for p in params if p[0].startswith(" * @param returnValue ")]
        params = [p for p in params if p not in returns]
        tags = [[" * @param connection A connection object."]]
        return_type = info["return_type"]
        if return_type["ctype"] != "void":
            tags += returns or [[" * @param returnValue " + value]]
            if return_type.get("nullable") and not return_type.get("is_class"):
                is_null = "returnValueIsNull Set to whether the value returned is null."
                tags.append([" * @param " + is_null])
        if instance is not None:
            tags.append([" * @param instance " + instance])
        body = [line for tag in tags + params for line in tag]
        info["documentation"] = "\n".join(lines[: starts[0]] + body + lines[-1:])

    def parse_context(self, context):
        def return_type(typ):
            typ["cvtype"] = typ["ctype"] + " *"
            typ["ccvtype"] = typ["cvtype"]
            return typ

        properties = collections.OrderedDict()
        for name, info in context["properties"].items():
            if info["getter"]:
                properties[name] = {
                    "remote_id": info["getter"]["remote_id"],
                    "parameters": [],
                    "return_type": return_type(info["type"]),
                    "documentation": info["documentation"],
                    "deprecated": info["getter"]["deprecated"],
                    "deprecated_reason": info["getter"]["deprecated_reason"],
                }
            if info["setter"]:
                properties["set_" + name] = {
                    "remote_id": info["setter"]["remote_id"],
                    "parameters": self.generate_context_parameters(
                        info["setter"]["remote_name"], info["setter"]["procedure"]
                    ),
                    "return_type": {"ctype": "void", "cvtype": None, "name": None},
                    "documentation": info["setter_documentation"],
                    "deprecated": info["setter"]["deprecated"],
                    "deprecated_reason": info["setter"]["deprecated_reason"],
                }

        for _, class_info in context["classes"].items():
            class_properties = collections.OrderedDict()
            for name, info in class_info["properties"].items():
                if info["getter"]:
                    class_properties[name] = {
                        "remote_id": info["getter"]["remote_id"],
                        "parameters": [],
                        "return_type": return_type(info["type"]),
                        "documentation": info["documentation"],
                        "deprecated": info["getter"]["deprecated"],
                        "deprecated_reason": info["getter"]["deprecated_reason"],
                    }
                if info["setter"]:
                    class_properties["set_" + name] = {
                        "remote_id": info["setter"]["remote_id"],
                        "parameters": [
                            self.generate_context_parameters(
                                info["setter"]["remote_name"],
                                info["setter"]["procedure"],
                            )[1]
                        ],
                        "return_type": {"ctype": "void", "cvtype": None, "name": None},
                        "return_set_client": False,
                        "documentation": info["setter_documentation"],
                        "deprecated": info["setter"]["deprecated"],
                        "deprecated_reason": info["setter"]["deprecated_reason"],
                    }
            class_info["properties"] = class_properties

        context["properties"] = properties

        for info in context["procedures"].values():
            self.add_param_docs(info)
        for info in context["properties"].values():
            self.add_param_docs(info, value="The value of the property.")
        for class_info in context["classes"].values():
            for info in class_info["methods"].values():
                self.add_param_docs(info, instance="The object to call the method on.")
            for info in class_info["static_methods"].values():
                self.add_param_docs(info)
            for info in class_info["properties"].values():
                self.add_param_docs(
                    info,
                    instance="The object whose property this is.",
                    value="The value of the property.",
                )

        # The type of the arguments of a server side function, which krpc_run_function in
        # krpc_cnano/functions.h passes to the internal KRPC.RunFunction
        if self._service == "KRPC":
            self._collection_types.add(
                self.types.list_type(self.types.nullable(self.types.bytes_type))
            )

        # C requires a struct to be declared before it is used, so a collection type has to
        # follow the collection types it contains. Several kRPC types share one C type, as
        # every class is a krpc_object_t and every enumeration a krpc_enum_t, so collections
        # are deduplicated by what they become in C rather than by what they are here.
        collection_types = collections.OrderedDict()
        for typ in self._definitions.collection_types(
            sorted(self._collection_types, key=self.parse_type_name)
        ):
            ctype = self.parse_collection_type(typ)
            for nullable_type in self.nullable_types_in(ctype):
                collection_types.setdefault(nullable_type["name"], nullable_type)
            collection_types.setdefault(ctype["name"], ctype)
        context["collection_types"] = list(collection_types.values())

        context["enum_value_macro"] = enum_value_macro
        return context


class CNanoDocParser(DocParser):
    language = CnanoLanguage()

    def parse_summary(self, node):
        return self.parse_node(node).strip()

    def parse_remarks(self, node):
        return "\n\n" + self.parse_node(node).strip()

    def parse_param(self, node):
        name = self.language.parse_parameter_name(node.attrib["name"])
        return "\n@param %s %s" % (name, self.parse_node(node).strip())

    def parse_returns(self, node):
        # A function returns an error code, and the value through its returnValue parameter
        return "\n@param returnValue %s" % self.parse_node(node).strip()

    def parse_paramref(self, node):
        return self.language.parse_parameter_name(node.attrib["name"])

    @staticmethod
    def parse_a(node):
        return '<a href="%s">%s</a>' % (node.attrib["href"], node.text)

    @staticmethod
    def parse_c(node):
        # A Markdown code span, in which Doxygen reads no commands
        return "`%s`" % node.text

    def parse_list(self, node):
        content = [
            "- %s\n" % self.parse_node(item[0], indent=2)[2:].rstrip() for item in node
        ]
        return "\n" + "".join(content)
