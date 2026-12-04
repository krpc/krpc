import collections
import hashlib
import itertools

from krpc.attributes import Attributes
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
    StructType,
    TupleType,
    ValueType,
)
from krpc.utils import lower_camel_case

from ..lang.java import GENERATED_TYPE_NAMES, JavaLanguage, type_name
from ..utils import as_type, is_nullable
from . import crefs
from .docparser import DocParser
from .generator import Generator


def _accessor_name(accessor):
    """The name a property accessor takes after get or set: the property's name as the server
    gives it."""
    name = accessor["remote_name"]
    if Attributes.is_a_class_member(name):
        return Attributes.get_class_member_name(name)
    return Attributes.get_property_name(name)


# The language name of the ServiceLoader file that lists the class tables of a jar's services
JAVA_CLASS_INDEX = "java-class-index"


def java_class_index(services):
    """The META-INF/services/krpc.client.ClassIndex file of a jar holding the generated code
    of the given services. It names the Classes table each service nests, which the client
    loads with ServiceLoader."""
    return "".join(
        "krpc.client.services.%s$Classes\n" % service for service in services
    )


class JavaGenerator(Generator[JavaLanguage]):
    language = JavaLanguage(qualified=True)

    def generate(self):
        # The class of a service nests Classes, and Java forbids a nested class named as its
        # enclosing class
        if self._service in GENERATED_TYPE_NAMES:
            raise RuntimeError(
                "A Java service cannot be named %s, which its generated code nests"
                % self._service
            )
        return super().generate()

    @staticmethod
    def parse_plain_cref_member(name):
        return lower_camel_case(name)

    def parse_type_specification(self, typ):
        if typ is None:
            return None
        if isinstance(typ, ValueType):
            return (
                "krpc.client.Types.createValue("
                + "krpc.schema.KRPC.Type.TypeCode.%s)"
                % Type.TypeCode.Name(typ.protobuf_type.code)
            )
        if isinstance(typ, (MessageType, StreamType, EventType)):
            return (
                "krpc.client.Types.createMessage("
                + "krpc.schema.KRPC.Type.TypeCode.%s)"
                % Type.TypeCode.Name(typ.protobuf_type.code)
            )
        if isinstance(typ, ClassType):
            return 'krpc.client.Types.createClass("%s", "%s")' % (
                typ.protobuf_type.service,
                typ.protobuf_type.name,
            )
        if isinstance(typ, EnumerationType):
            return 'krpc.client.Types.createEnumeration("%s", "%s")' % (
                typ.protobuf_type.service,
                typ.protobuf_type.name,
            )
        if isinstance(typ, StructType):
            return 'krpc.client.Types.createStruct("%s", "%s")' % (
                typ.protobuf_type.service,
                typ.protobuf_type.name,
            )
        if isinstance(typ, TupleType):
            return "krpc.client.Types.createTuple(%s)" % ",".join(
                self._at_position(t) for t in typ.value_types
            )
        if isinstance(typ, ListType):
            return "krpc.client.Types.createList(%s)" % self._at_position(
                typ.value_type
            )
        if isinstance(typ, SetType):
            return "krpc.client.Types.createSet(%s)" % self._at_position(typ.value_type)
        if isinstance(typ, DictionaryType):
            return "krpc.client.Types.createDictionary(%s, %s)" % (
                self._at_position(typ.key_type),
                self._at_position(typ.value_type),
            )
        raise RuntimeError("Unknown type " + typ)

    def _at_position(self, typ):
        """The specification of a type at a parameter, or at a position inside a value,
        named as the nullable form where that position can hold null"""
        spec = self.parse_type_specification(typ)
        return "krpc.client.Types.nullable(%s)" % spec if typ.nullable else spec

    def parse_documentation(self, documentation):
        documentation = JavaDocParser(self.parse_cref).parse(documentation)
        if documentation == "":
            return ""
        lines = ["/**"] + [" * " + line for line in documentation.split("\n")] + [" */"]
        return "\n".join(line.rstrip() for line in lines)

    def format_cref(self, target):
        # An exception with no class of its own is referred to by the type it is thrown as
        if target.kind == crefs.EXCEPTION:
            alias = self.language.exception_alias(
                target.service, target.type, self.mapped_type(target)
            )
            if alias is not None:
                return "{@link %s}" % alias
        name = target.service
        if target.type is not None:
            name += "." + type_name(target.type)
        if target.member is None:
            return "{@link %s}" % name
        if target.kind in (crefs.PROPERTY, crefs.CLASS_PROPERTY):
            if target.getter:
                member = self.language.accessor_name("get", target.member) + "()"
            else:
                member = self.language.accessor_name("set", target.member)
        elif target.kind == crefs.ENUMERATION_VALUE:
            member = self.language.parse_enum_value_name(target.member)
        elif target.kind == crefs.STRUCT_FIELD:
            member = self.language.accessor_name("get", target.member) + "()"
        else:
            member = self.language.parse_name(target.member)
        return "{@link %s#%s}" % (name, member)

    def _make_return_type(self, info):
        return_type = self.get_return_type(info["procedure"])
        return {
            "name": info["return_type"],
            "spec": self.parse_type_specification(return_type),
            # The stub reads is_null where the return type says the value can be null
            "nullable": is_nullable(return_type),
        }

    def add_struct_field_specifications(self, context):
        """Add to every field of a structure the type specification and the accessor name its
        generated declaration is written with"""
        for struct_info in context["structs"].values():
            for field in struct_info["fields"]:
                field["spec"] = self._at_position(field["krpc_type"])
                field["accessor_name"] = self.language.accessor_name(
                    "get", field["remote_name"]
                )

    def add_class_bases(self, context):
        """Derive each class from its base, leaving each inherited member to the base class.
        The Bound of a class derives from the Bound of its nearest base with one, as its bind
        hides that base's bind."""
        self.derive_class_bases(
            context, self.language.qualified_class, "krpc.client.RemoteObject"
        )
        for class_name, cls in context["classes"].items():
            static_base = self.static_base(class_name)
            cls["bound_base"] = (
                None
                if static_base is None
                else self.language.qualified_class(*static_base) + ".Bound"
            )

    def parse_context(self, context):
        self.add_class_bases(context)

        # Expand service properties into get and set methods
        properties = collections.OrderedDict()
        for info in context["properties"].values():
            if info["getter"]:
                properties[
                    self.language.accessor_name("get", _accessor_name(info["getter"]))
                ] = {
                    "procedure": info["getter"]["procedure"],
                    "remote_name": info["getter"]["remote_name"],
                    "parameters": [],
                    "return_type": info["type"],
                    "documentation": info["documentation"],
                    "deprecated": info["deprecated"],
                    "deprecated_reason": info["deprecated_reason"],
                }
            if info["setter"]:
                properties[
                    self.language.accessor_name("set", _accessor_name(info["setter"]))
                ] = {
                    "procedure": info["setter"]["procedure"],
                    "remote_name": info["setter"]["remote_name"],
                    "parameters": self.generate_context_parameters(
                        info["setter"]["remote_name"], info["setter"]["procedure"]
                    ),
                    "return_type": "void",
                    "documentation": info["setter_documentation"],
                    "deprecated": info["deprecated"],
                    "deprecated_reason": info["deprecated_reason"],
                }
        context["properties"] = properties

        # Expand class properties into get and set methods
        for class_info in context["classes"].values():
            class_properties = collections.OrderedDict()
            for info in class_info["properties"].values():
                if info["getter"]:
                    class_properties[
                        self.language.accessor_name(
                            "get", _accessor_name(info["getter"])
                        )
                    ] = {
                        "procedure": info["getter"]["procedure"],
                        "remote_name": info["getter"]["remote_name"],
                        "parameters": [],
                        "return_type": info["type"],
                        "documentation": info["documentation"],
                        "deprecated": info["deprecated"],
                        "deprecated_reason": info["deprecated_reason"],
                    }
                if info["setter"]:
                    class_properties[
                        self.language.accessor_name(
                            "set", _accessor_name(info["setter"])
                        )
                    ] = {
                        "procedure": info["setter"]["procedure"],
                        "remote_name": info["setter"]["remote_name"],
                        "parameters": [
                            self.generate_context_parameters(
                                info["setter"]["remote_name"],
                                info["setter"]["procedure"],
                            )[1]
                        ],
                        "return_type": "void",
                        "documentation": info["setter_documentation"],
                        "deprecated": info["deprecated"],
                        "deprecated_reason": info["deprecated_reason"],
                    }
            class_info["properties"] = class_properties

        # Add type specifications to types
        procedures = (
            list(context["procedures"].values())
            + list(context["properties"].values())
            + list(
                itertools.chain(
                    *[
                        class_info["static_methods"].values()
                        for class_info in context["classes"].values()
                    ]
                )
            )
        )
        for info in procedures:
            info["return_type"] = self._make_return_type(info)
            pos = 0
            for i, pinfo in enumerate(info["parameters"]):
                param_type = as_type(
                    self.types, info["procedure"]["parameters"][i]["type"]
                )
                pinfo["type"] = {
                    "name": pinfo["type"],
                    "spec": self._at_position(param_type),
                }
                pos += 1

        for class_info in context["classes"].values():
            items = list(class_info["methods"].values()) + list(
                class_info["properties"].values()
            )
            for info in items:
                info["return_type"] = self._make_return_type(info)
                pos = 0
                for i, pinfo in enumerate(info["parameters"]):
                    param_type = as_type(
                        self.types, info["procedure"]["parameters"][i + 1]["type"]
                    )
                    pinfo["type"] = {
                        "name": pinfo["type"],
                        "spec": self._at_position(param_type),
                    }
                    pos += 1

        self.add_struct_field_specifications(context)

        # Add serial version UIDs to classes
        items = list(context["classes"].items()) + list(context["exceptions"].items())
        for class_name, cls in items:
            tohash = self.service_name + "." + class_name
            hsh = hashlib.sha1(tohash.encode("utf-8")).hexdigest()
            cls["serial_version_uid"] = int(hsh, 16) % (10**18)

        # Append an @deprecated javadoc tag for every deprecated member/type
        deprecatable = (
            list(context["procedures"].values())
            + list(context["properties"].values())
            + list(context["enumerations"].values())
            + list(context["structs"].values())
            + list(context["exceptions"].values())
            + list(context["classes"].values())
        )
        for enm in context["enumerations"].values():
            deprecatable += list(enm["values"])
        deprecatable += [
            field
            for struct_info in context["structs"].values()
            for field in struct_info["fields"]
        ]
        for cls in context["classes"].values():
            deprecatable += (
                list(cls["methods"].values())
                + list(cls["static_methods"].values())
                + list(cls["properties"].values())
            )
        for info in deprecatable:
            self.add_deprecated_javadoc(info)

        context["types_table"] = self.build_types_table(context)

        self.escape_type_names(context)
        return context

    @staticmethod
    def escape_type_names(context):
        """Key the types of the service by their names in the generated code, keeping the name
        the server gives each"""
        for kind in ("classes", "enumerations", "structs", "exceptions"):
            types = collections.OrderedDict()
            for name, info in context[kind].items():
                info["remote_name"] = name
                types[type_name(name)] = info
            context[kind] = types

    def build_types_table(self, context):
        # Flat table of every procedure's return and parameter type specs, used
        # to populate the _Types lookup maps. Instance members take the owning
        # class as their leading parameter; static members do not.
        table = [
            self.make_types_entry(info)
            for info in list(context["procedures"].values())
            + list(context["properties"].values())
        ]
        for class_name, class_info in context["classes"].items():
            for info in list(class_info["methods"].values()) + list(
                class_info["properties"].values()
            ):
                table.append(self.make_types_entry(info, class_name))
            for info in class_info["static_methods"].values():
                table.append(self.make_types_entry(info))
        return table

    def make_types_entry(self, info, class_name=None):
        parameter_specs = []
        if class_name is not None:
            parameter_specs.append(
                'krpc.client.Types.createClass("%s", "%s")'
                % (self.service_name, class_name)
            )
        parameter_specs += [p["type"]["spec"] for p in info["parameters"]]
        return {
            "remote_name": info["remote_name"],
            "return_spec": (
                info["return_type"]["spec"]
                if info["return_type"]["name"] != "void"
                else None
            ),
            "parameter_specs": parameter_specs,
        }

    @staticmethod
    def add_deprecated_javadoc(info):
        if not info.get("deprecated") or not info.get("deprecated_reason"):
            return
        tag = " * @deprecated " + info["deprecated_reason"]
        documentation = info.get("documentation", "")
        if documentation:
            lines = documentation.split("\n")
            # lines[-1] is the closing ' */'
            info["documentation"] = "\n".join(lines[:-1] + [" *", tag, " */"])
        else:
            info["documentation"] = "\n".join(["/**", tag, " */"])


class JavaDocParser(DocParser):
    language = JavaLanguage()

    def parse_summary(self, node):
        return self.parse_node(node).strip()

    def parse_remarks(self, node):
        return "\n\n" + self.parse_node(node).strip()

    def parse_param(self, node):
        name = self.language.parse_parameter_name(node.attrib["name"])
        return "\n@param %s %s" % (name, self.parse_node(node).strip())

    def parse_returns(self, node):
        return "\n@return %s" % self.parse_node(node).strip()

    def parse_paramref(self, node):
        return self.language.parse_parameter_name(node.attrib["name"])

    @staticmethod
    def parse_a(node):
        return '<a href="%s">%s</a>' % (node.attrib["href"], node.text)

    @staticmethod
    def parse_c(node):
        return "{@code %s}" % node.text

    def parse_list(self, node):
        content = [
            "<li>%s\n" % self.parse_node(item[0], indent=2)[2:].rstrip()
            for item in node
        ]
        return "<ul>\n" + "".join(content) + "</ul>"
