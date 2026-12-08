"""The Rust stubs of a service: one module per service. Each member makes its call and
blocks, and has a `_call` form that returns the call, which async code awaits and which adds
a stream, and a `_call_template` form. A parameter with a default is an `Option`, which None
leaves out of the call."""

from krpc.schema.KRPC_pb2 import Type
from krpc.types import EventType

from ..lang.cpp import helper_names
from ..lang.rust import (
    CRATE,
    RustLanguage,
    Unsupported,
    crate_path,
    exception_type_name,
    flag_constant,
    type_name,
)
from . import crefs
from .docparser import FlatDocParser
from .generator import (
    CLASS_SETTER,
    SETTER,
    STATIC_METHOD,
    Generator,
    classify,
    string_literal,
)


def _doc_lines(text, indent=""):
    """Text as the lines of a Rust doc comment"""
    if not text:
        return []
    lines = []
    for paragraph in text.strip("\n").split("\n"):
        lines.append(indent + ("/// " + paragraph).rstrip())
    return lines


class RustGenerator(Generator[RustLanguage]):
    language = RustLanguage()

    def __init__(self, macro_template, service, definitions, includes=None):
        super().__init__(macro_template, service, definitions, includes)
        self.language = RustLanguage(service)

    @property
    def client_module(self):
        return self.language.root

    @client_module.setter
    def client_module(self, root):
        self.language.root = root

    # Documentation

    def parse_documentation(self, documentation):
        return RustDocParser(self.parse_cref, self.language).parse(documentation)

    def format_cref(self, target):
        # A member of another service is named by its full path, as krpc::ArgumentError would
        # name the client's own error
        if target.service == self._service:
            prefix = ""
        else:
            prefix = crate_path(target.service) + "::"
        name = self.language.parse_name
        service = type_name(target.service)
        if target.kind == crefs.SERVICE:
            return "`%s%s`" % (prefix, service)
        typ = type_name(target.type) if target.type else None
        if target.kind == crefs.EXCEPTION:
            if self.language.exception_alias(target.service, target.type, ""):
                return "`%s::StreamError`" % CRATE
            return "`%s%s`" % (prefix, exception_type_name(target.type))
        if target.kind in (crefs.CLASS, crefs.ENUMERATION, crefs.STRUCT):
            return "`%s%s`" % (prefix, typ)
        if target.kind == crefs.PROCEDURE:
            return "`%s%s::%s`" % (prefix, service, name(target.member))
        if target.kind in (crefs.PROPERTY, crefs.CLASS_PROPERTY):
            owner = service if target.kind == crefs.PROPERTY else typ
            member = self.language.member_name(target.member, not target.getter)
            return "`%s%s::%s`" % (prefix, owner, member)
        if target.kind == crefs.ENUMERATION_VALUE:
            return "`%s%s::%s`" % (prefix, typ, type_name(target.member))
        return "`%s%s::%s`" % (prefix, typ, name(target.member))

    def _doc(self, info, extra="", indent=""):
        """The lines of the doc comment of a definition in the context"""
        text = info["documentation"]
        if extra:
            text = (text + "\n\n" + extra) if text else extra
        return _doc_lines(text, indent)

    @staticmethod
    def _deprecated(info, indent=""):
        """The deprecated attribute of a definition in the context, or None"""
        if not info["deprecated"]:
            return None
        if info["deprecated_reason"]:
            return '%s#[deprecated(note = "%s")]' % (
                indent,
                string_literal(info["deprecated_reason"]),
            )
        return "%s#[deprecated]" % indent

    def _info(self, defn):
        """The documentation and deprecation of a definition, as the context gives them"""
        return {
            "documentation": self.parse_documentation(defn.get("documentation", "")),
            "deprecated": defn.get("deprecated", False),
            "deprecated_reason": self.parse_deprecation_reason(
                defn.get("deprecated_reason", "")
            ),
        }

    # Context

    # The shared context keeps each type as it is, for the Rust forms to name it
    def parse_type(self, typ):
        return typ

    def parse_return_type(self, typ):
        return typ

    def parse_parameter_type(self, typ):
        return typ

    def parse_default_value(self, value, typ):
        """A default as the documentation of a member gives it"""
        if value is None:
            return "null"
        return "`%s`" % self.language.default_value(value, typ)

    def parse_context(self, context):
        members = self.members()
        classes = [
            self._class(name, cls, context["service_id"], members)
            for name, cls in context["classes"].items()
        ]
        result = {
            "service_name": self._service,
            "service_type": type_name(self._service),
            "rt": self.language.root,
            "private": self.language.private(""),
            "service_doc": self._doc(
                {"documentation": context["service_documentation"]}
            ),
            "service_deprecated": self._deprecated(
                {
                    "deprecated": context["service_deprecated"],
                    "deprecated_reason": context["service_deprecated_reason"],
                }
            ),
            "enums": [
                self._enum(name, enum) for name, enum in context["enumerations"].items()
            ],
            "structs": [
                self._struct(name, struct)
                for name, struct in context["structs"].items()
            ],
            "classes": classes,
            "service_members": [m for m in members if m["owner"] is None],
            "exceptions": [
                {
                    "name": exception_type_name(name),
                    "remote_name": name,
                    "doc": self._doc(exception),
                    "deprecated": self._deprecated(exception),
                }
                for name, exception in context["exceptions"].items()
                if exception["alias"] is None
            ],
        }
        _check_unique(
            "%s module" % self._service,
            [result["service_type"]]
            + [x["name"] for x in result["enums"]]
            + [x["name"] for x in result["structs"]]
            + [x["name"] for x in classes]
            + [x["name"] + "Bound" for x in classes if x["statics"]]
            + [x["name"] for x in result["exceptions"]],
        )
        return result

    def _enum(self, name, enum):
        indent = "        " if enum["flags"] else "    "
        values = [
            {
                "name": value["name"],
                "constant": flag_constant(value["remote_name"]),
                "value": value["value"],
                "doc": self._doc(value, indent=indent),
                "deprecated": self._deprecated(value, indent),
            }
            for value in enum["values"]
        ]
        _check_unique(
            "%s.%s" % (self._service, name),
            [x["constant" if enum["flags"] else "name"] for x in values],
        )
        # A flags enumeration is declared inside the bitflags macro
        outer = "    " if enum["flags"] else ""
        return {
            "name": type_name(name),
            "remote_name": name,
            "doc": self._doc(enum, indent=outer),
            "deprecated": self._deprecated(enum, outer),
            "flags": enum["flags"],
            "values": values,
        }

    def _struct(self, name, struct):
        typ = self.types.as_type(
            Type(code=Type.STRUCT, service=self._service, name=name)
        )
        fields = []
        for field in struct["fields"]:
            field_type = field["krpc_type"]
            try:
                fields.append(
                    {
                        "name": field["name"],
                        "type": self.language.parse_type(field_type),
                        "encode": self.language.nested_encoder(field_type),
                        "decode": self.language.nested_decoder(field_type),
                        "doc": self._doc(field, indent="    "),
                        "deprecated": self._deprecated(field, "    "),
                    }
                )
            except Unsupported as ex:
                raise RuntimeError(
                    "%s.%s has a field of a type the Rust client has no form for"
                    % (self._service, name)
                ) from ex
        return {
            "name": type_name(name),
            "remote_name": name,
            "doc": self._doc(struct),
            "deprecated": self._deprecated(struct),
            "fields": fields,
            "hash": self.language.hashable(typ),
            "order": self.language.orderable(typ),
            "default": self.language.has_default(typ),
        }

    def _class(self, name, cls, service_id, members):
        class_members = [
            m for m in members if m["owner"] == name and m["kind"] == "method"
        ]
        statics = [m for m in members if m["owner"] == name and m["kind"] == "static"]
        _check_unique(
            "%s.%s" % (self._service, name),
            _names(class_members + statics),
        )
        ancestors = [
            self.language.qualified(*x)
            for x in self.class_ancestors(self._service, name)
        ]
        return {
            "name": type_name(name),
            "remote_name": name,
            "service_id": service_id,
            "class_id": cls["id"],
            "ancestors": ancestors,
            "doc": self._doc(cls),
            "deprecated": self._deprecated(cls),
            "members": class_members,
            "statics": statics,
        }

    def members(self):
        """The members the stubs generate, one per procedure the client has a form for. A
        class leaves the members it inherits to the base class that declares them."""
        members = []
        for name, procedure in self._calls.items():
            if (
                procedure["class"] is not None
                and procedure["kind"] != STATIC_METHOD
                and self.is_inherited(
                    procedure["class"], procedure["kind"], procedure["member"]
                )
            ):
                continue
            try:
                members.append(self._member(name, procedure))
            except Unsupported:
                continue
        self._name_helpers(members)
        _check_unique(
            "%s service" % self._service,
            ["new"] + _names([m for m in members if m["owner"] is None]),
        )
        return members

    def helper_scope_name(self, kind, member):
        return self._member_name(kind, member)

    def _member_name(self, member_kind, member):
        """The name of the function of a member"""
        return self.language.member_name(member, member_kind in (SETTER, CLASS_SETTER))

    def _name_helpers(self, members):
        """Name the call and call template forms of each member, apart from the other members
        of its scope: the service, or a class with its bases and the classes derived from it,
        whose members a member hides through Deref"""
        scopes = {None: set(m["name"] for m in members if m["owner"] is None)}
        for m in members:
            owner = m["owner"]
            if owner not in scopes:
                scopes[owner] = self.helper_scope(self._service, owner)
            names = scopes[owner]
            helpers = helper_names(m["name"].rstrip("_"), names)
            m["call_name"] = helpers["call"]
            # A call that returns an event has no template, as a function cannot make it
            m["template"] = None if m["event"] else helpers["call_template"]

    def _member(self, name, procedure):
        member_kind, owner, member = classify(procedure)
        if member_kind == STATIC_METHOD:
            kind = "static"
        elif owner is not None:
            kind = "method"
        else:
            kind = "service"
        rust_name = self._member_name(member_kind, member)

        return_type = self.get_return_type(procedure)
        event = isinstance(return_type, EventType)
        rust_type = self.language.parse_type(return_type)

        parameters = self.generate_context_parameters(name, procedure)
        first = 1 if kind == "method" else 0
        # The names the generated function declares beside its parameters
        reserved = {"client"} if kind == "static" else set()
        params = []
        args = []
        if kind == "method":
            owner_type = self.types.as_type(
                Type(code=Type.CLASS, service=self._service, name=owner)
            )
            args.append(
                "::std::option::Option::Some(%s(0, self, %s))"
                % (self.language.codec("arg"), self.language.encoder(owner_type))
            )
        defaults = []
        for i, parameter in enumerate(parameters[first:], first):
            typ = parameter["type"]
            local = parameter["name"]
            if local in reserved:
                local += "_"
            default = "default_value" in parameter
            param_type = self.language.parameter_type(typ)
            if default:
                # None leaves the argument out, so that the server passes its default
                param_type = "::std::option::Option<%s>" % param_type
                defaults.append((local, parameter["default_value"]))
            params.append({"name": local, "type": param_type})
            args.append(self.language.argument(i, local, typ, default))

        info = self._info(procedure)
        if event:
            call_type = self.language.runtime("EventCall")
            constructor = self.language.private("event_call")
            decoder = ""
        else:
            call_type = "%s<%s>" % (self.language.runtime("Call"), rust_type)
            constructor = self.language.private("call")
            decoder = self.language.result_decoder(return_type) + ", "
        extra = ""
        if defaults:
            extra = "Arguments with defaults, which `None` passes:\n\n" + "\n".join(
                "- `%s`, which defaults to %s" % default for default in defaults
            )
        return {
            "kind": kind,
            "owner": owner,
            "name": rust_name,
            # The helper name, set by _name_helpers
            "call_name": None,
            "procedure": name,
            "params": params,
            "return_type": rust_type,
            "call_type": call_type,
            # The method of the call that makes it and blocks
            "wait": "event" if event else "wait",
            "call_doc": "The call of [`Self::%s`], %s."
            % (
                rust_name,
                "whose event async code adds"
                if event
                else "which async code awaits, or a server side function takes",
            ),
            "constructor": '%s(%%s, "%s", "%s", %s[%s])'
            % (constructor, self._service, name, decoder, ", ".join(args)),
            "event": event,
            # The helper name, set by _name_helpers, where the member has a template
            "template": None,
            "doc": self._doc(info, extra, indent="    "),
            "deprecated": self._deprecated(info),
        }


def _names(members):
    """The names of the functions members declare: their own, and their other forms'"""
    return [
        name
        for m in members
        for name in (m["name"], m["call_name"], m["template"])
        if name
    ]


def _check_unique(scope, names):
    seen = set()
    for name in names:
        if name in seen:
            raise RuntimeError("Two Rust items named %s in %s" % (name, scope))
        seen.add(name)


class RustDocParser(FlatDocParser):
    """Converts documentation to the text of a Rust doc comment, in Markdown"""

    @staticmethod
    def escape(text):
        return _escape(text)

    def parse_paramref(self, node):
        return "`%s`" % self.language.parse_name(node.attrib["name"])

    @staticmethod
    def parse_a(node):
        return "[%s](%s)" % (" ".join((node.text or "").split()), node.attrib["href"])

    @staticmethod
    def parse_c(node):
        return "`%s`" % (node.text or "")

    def parse_list(self, node):
        lines = ["- " + self.parse_node(item[0]).strip() for item in node]
        return "\n\n" + "\n".join(lines) + "\n\n"


def _escape(text):
    """Text with the characters that Markdown or rustdoc would read as markup escaped"""
    return (
        text.replace("\\", "\\\\")
        .replace("[", "\\[")
        .replace("]", "\\]")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
        .replace("*", "\\*")
        .replace("_", "\\_")
    )
