import collections
import re
from xml.sax.saxutils import escape, unescape

from krpc.types import (
    DictionaryType,
    ListType,
    SetType,
    StructType,
    TupleType,
)
from krpc.utils import lower_camel_case

from ..lang.csharp import CsharpLanguage, service_accessor, type_name
from ..utils import as_type
from . import crefs
from .docparser import render_markup, warn_markup
from .generator import Generator

# The <math> and <unit> elements, which C# documentation tools do not know
_MATH = re.compile(r"<(math|unit)>(.*?)</\1>", re.DOTALL)
# A parameter named in the documentation, which names it as the code does
_PARAM = re.compile(r'(<param(?:ref)? name=")([^"]*)"')
_CREF = re.compile(r'cref="([^"]*)"')


def _render_math(match):
    source = unescape(match.group(2))
    return escape(render_markup(match.group(1), source, match.string))


class CsharpGenerator(Generator[CsharpLanguage]):
    language = CsharpLanguage()

    def __init__(self, macro_template, service, definitions, includes=None):
        super().__init__(macro_template, service, definitions, includes)
        # The specs the generated stubs name, each held in a static field of its own
        self._type_specs = {}

    def parse_documentation(self, documentation):
        documentation = documentation.replace("<doc>", "").replace("</doc>", "").strip()
        documentation = _MATH.sub(_render_math, documentation)

        def resolve(match):
            reference = self.parse_cref(match.group(1))
            if reference is None:
                warn_markup("unknown cref '%s'" % match.group(1), documentation)
                return match.group(0)
            return 'cref="%s"' % reference

        documentation = _CREF.sub(resolve, documentation)
        documentation = _PARAM.sub(
            lambda m: m.group(1) + self.language.parse_parameter_name(m.group(2)) + '"',
            documentation,
        )
        if documentation == "":
            return ""
        lines = ["/// " + line for line in documentation.split("\n")]
        content = "\n".join(line.rstrip() for line in lines)
        content = content.replace("  <param", "<param")
        content = content.replace("  <returns", "<returns")
        content = content.replace("  <remarks", "<remarks")
        return content

    def format_cref(self, target):
        # An exception with no class of its own is referred to by the type it is thrown as
        if target.kind == crefs.EXCEPTION:
            typ = self.language.exception_type(
                target.service, target.type, self.mapped_type(target)
            )
            if typ is not None:
                return typ
        # Without a prefix, so that the compiler resolves and checks it. A member of the
        # service is a member of its Service class.
        name = "global::KRPC.Client.Services." + target.service + "."
        name += target.type or "Service"
        if target.member is not None:
            name += "." + self.language.parse_name(target.member)
        return name

    def generate_context_parameters(self, name, procedure):
        parameters = super().generate_context_parameters(name, procedure)
        for i, parameter in enumerate(parameters):
            typ = as_type(self.types, procedure["parameters"][i]["type"])
            parameter["spec"] = self.parse_type_specification(typ)
            if parameter["nullable"] and self.language.takes_the_nullable_form(typ):
                parameter["type"] += "?"
            if "default_value" not in parameter:
                parameter["name_value"] = parameter["name"]
                continue
            if self.language.default_is_null(typ):
                if isinstance(typ, StructType) and not parameter["type"].endswith("?"):
                    parameter["type"] += "?"
                parameter["name_value"] = "%s ?? %s" % (
                    parameter["name"],
                    parameter["default_value"],
                )
                parameter["default_value"] = "null"
            else:
                parameter["name_value"] = parameter["name"]
        return parameters

    def _apply_return_nullable(self, info):
        typ = self.get_return_type(info["procedure"])
        info["return_spec"] = self.parse_type_specification(typ)
        if info["return_is_nullable"] and self.language.takes_the_nullable_form(typ):
            info["return_type"] += "?"

    def _apply_property_nullable(self, info):
        # A property's value type is the same on its getter and its setter, so read it
        # from whichever accessor exists.
        typ = None
        if info["getter"]:
            typ = self.get_return_type(info["getter"]["procedure"])
        elif info["setter"]:
            param = info["setter"]["procedure"]["parameters"][-1]
            typ = as_type(self.types, param["type"])
        info["return_spec"] = self.parse_type_specification(typ)
        if info["return_is_nullable"] and self.language.takes_the_nullable_form(typ):
            info["type"] += "?"

    def parse_type_specification(self, typ):
        """The expression a generated stub names in place of the type of a slot. A slot
        carries a null out of band, and its spec says whether it can hold one, so the
        encoder refuses a null for a slot that cannot.

        Each spec is built once and held in a static field, as building one on every call
        would allocate where naming a type does not."""
        if typ is None:
            return "null"
        if typ.nullable:
            expression = self._named_specification(typ, nullable=True)
        elif self._names_a_position(typ):
            expression = self._named_specification(typ)
        else:
            expression = self._plain_specification(typ)
        if expression not in self._type_specs:
            self._type_specs[expression] = "_TypeSpecs.Spec%d" % len(self._type_specs)
        return self._type_specs[expression]

    def _specification_at_position(self, typ):
        """The expression that builds the spec of a value at a position inside another value.
        A position carries a null in the value, so a nullable type is named as one."""
        if typ.nullable:
            return self._named_specification(typ, nullable=True)
        if self._names_a_position(typ):
            return self._named_specification(typ)
        return self._plain_specification(typ)

    def _named_specification(self, typ, nullable=False):
        # A spec names the values a type contains by their position, so one that says nothing
        # is kept in place and only trailing ones are dropped
        contained = self._contained_positions(typ)
        args = [self._specification_at_position(t) for t in contained]
        while args and args[-1] == self._plain_specification(contained[len(args) - 1]):
            args.pop()
        return "%s (typeof(%s)%s)" % (
            (
                "global::KRPC.Client.TypeSpec.Null"
                if nullable
                else "new global::KRPC.Client.TypeSpec"
            ),
            self.parse_type(typ),
            "".join(", " + arg for arg in args),
        )

    def _plain_specification(self, typ):
        """The spec of a type that names no position of its own, which the C# type gives"""
        return "global::KRPC.Client.TypeSpec.For (typeof(%s))" % self.parse_type(typ)

    @staticmethod
    def _contained_positions(typ):
        """The values the type contains, in the order the encoding holds them"""
        if isinstance(typ, (ListType, SetType)):
            return [typ.value_type]
        if isinstance(typ, DictionaryType):
            return [typ.key_type, typ.value_type]
        if isinstance(typ, TupleType):
            return list(typ.value_types)
        if isinstance(typ, StructType):
            return list(typ.field_types)
        return []

    def _names_a_position(self, typ, seen=None):
        """Whether a position inside the type can hold null and cannot say so through its C#
        type, which is every reference-typed position. A structure field says so on the
        generated field, so only the positions nested inside one count. Seen holds the
        structures already looked inside, as a structure can hold itself."""
        seen = set() if seen is None else seen
        declared = not isinstance(typ, StructType)
        if not declared:
            if typ in seen:
                return False
            seen.add(typ)
        return any(
            (declared and t.nullable and not self.language.takes_the_nullable_form(t))
            or self._names_a_position(t, seen)
            for t in self._contained_positions(typ)
        )

    def _procedure_specs(self):
        """The specs of the procedures whose values a call built from an expression cannot
        read off the C# types it has. Such a call names a nullable reference-typed position
        inside a value, or a nullable reference-typed parameter, nowhere else, so the stub's
        spec is looked up by procedure name.
        """
        specs = []
        for name, procedure in self._calls.items():
            return_type = self.get_return_type(procedure)
            parameter_types = [
                as_type(self.types, x["type"]) for x in procedure["parameters"]
            ]
            types = parameter_types + ([] if return_type is None else [return_type])
            if not any(self._names_a_position(typ) for typ in types) and not any(
                typ.nullable and not self.language.takes_the_nullable_form(typ)
                for typ in parameter_types
            ):
                continue
            specs.append(
                {
                    "name": name,
                    "return_spec": (
                        None
                        if return_type is None
                        else self.parse_type_specification(return_type)
                    ),
                    "parameter_specs": [
                        self.parse_type_specification(typ) for typ in parameter_types
                    ],
                }
            )
        return specs

    def add_struct_field_nullability(self, context):
        """Give every nullable field of a structure the C# type that holds a null. A value
        type takes the nullable form T?, and a reference type is marked with an attribute, as
        it is nullable in C# whether the service declares it so or not."""
        for struct_info in context["structs"].values():
            for field in struct_info["fields"]:
                if not field["krpc_type"].nullable:
                    continue
                if self.language.takes_the_nullable_form(field["krpc_type"]):
                    field["type"] += "?"
                else:
                    field["attribute"] = "global::KRPC.Client.Attributes.KRPCNullable"

    def add_class_bases(self, context):
        """Derive each class from its base, leaving each inherited member to the base class.
        A class hides the Bind and Bound of a base that has static methods."""
        self.derive_class_bases(
            context,
            self.language.qualified_class,
            "global::KRPC.Client.RemoteObject",
        )
        for class_name, cls in context["classes"].items():
            cls["hides_bind"] = self.static_base(class_name) is not None

    def rename_members_named_as_their_type(self, context):
        """Suffix a member that shares the name of the type that holds it with an underscore,
        as a keyword is, since C# allows no such member. Give every structure field the name
        its constructor parameter is written with."""

        def rename(members, type_name):
            return collections.OrderedDict(
                (name + "_" if name == type_name else name, info)
                for name, info in members.items()
            )

        context["procedures"] = rename(context["procedures"], "Service")
        context["properties"] = rename(context["properties"], "Service")
        for class_name, cls in context["classes"].items():
            for kind in ("methods", "static_methods", "properties"):
                cls[kind] = rename(cls[kind], type_name(class_name))
        for struct_name, struct_info in context["structs"].items():
            for field in struct_info["fields"]:
                if field["name"] == type_name(struct_name):
                    field["name"] += "_"
                field["parameter_name"] = self.language.parse_name(
                    lower_camel_case(field["name"])
                )

    def parse_context(self, context):
        for info in context["procedures"].values():
            self._apply_return_nullable(info)
        for info in context["properties"].values():
            self._apply_property_nullable(info)
        for class_name, cls in context["classes"].items():
            # A class method passes the object it is called on as its first argument
            cls["spec"] = self.parse_type_specification(
                self.types.class_type(self.service_name, class_name)
            )
            for info in cls["methods"].values():
                self._apply_return_nullable(info)
            for info in cls["static_methods"].values():
                self._apply_return_nullable(info)
            for info in cls["properties"].values():
                self._apply_property_nullable(info)
        self.add_struct_field_nullability(context)
        self.add_class_bases(context)
        self.rename_members_named_as_their_type(context)
        context["procedure_specs"] = self._procedure_specs()
        context["type_specs"] = [
            {"name": name.split(".")[-1], "spec": expression}
            for expression, name in self._type_specs.items()
        ]
        context["service_accessor"] = service_accessor(self.service_name)
        for info in context["exceptions"].values():
            info["message_arguments"] = self.language.message_arguments(info["native"])
        # The types of the service, by their names in the generated code, keeping the name
        # the server gives each
        for kind in ("classes", "enumerations", "structs", "exceptions"):
            types = collections.OrderedDict()
            for name, info in context[kind].items():
                info["remote_name"] = name
                types[type_name(name)] = info
            context[kind] = types
        return context
