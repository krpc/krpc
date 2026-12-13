from ..lang.rust import (
    CRATE,
    RustLanguage,
    Unsupported,
    crate_path,
    enum_value_name,
    exception_type_name,
    type_name,
)
from .domain import Domain
from .nodes import (
    Class,
    ClassMethod,
    ClassProperty,
    ClassStaticMethod,
    Enumeration,
    EnumerationValue,
    ExceptionNode,
    Procedure,
    Property,
    Service,
    Struct,
    StructField,
)

# The standard library paths the stubs spell in full, as the docs show them
_STD = (
    ("::std::option::Option", "Option"),
    ("::std::vec::Vec", "Vec"),
    ("::std::collections::HashSet", "HashSet"),
    ("::std::collections::HashMap", "HashMap"),
    ("::std::string::String", "String"),
)


def _short(text):
    for path, name in _STD:
        text = text.replace(path, name)
    return text


class RustDomain(Domain[RustLanguage]):
    name = "rust"
    prettyname = "Rust"
    sphinxname = "rust"
    highlight = "rust"
    codeext = "rs"
    # The names of the stubs, as written from a crate that uses the client
    language = RustLanguage(external=True)

    def currentmodule(self, name):
        super().currentmodule(name)
        self.language.service = name
        return ".. rust:module:: %s" % crate_path(name)

    @staticmethod
    def type_name(name):
        return type_name(name)

    @staticmethod
    def enumeration_value_name(value, flags):
        return enum_value_name(value, flags)

    def type(self, typ):
        return _short(self.language.parse_type(typ))

    def parameter_name(self, name):
        return self.language.parse_parameter_name(name)

    def _parameter(self, p):
        if p.has_default_value:
            typ = self.language.defaulted_parameter_type(p.type)
        else:
            typ = self.language.parameter_type(p.type)
        return "%s: %s" % (self.parameter_name(p.name), _short(typ))

    def signature(self, x):
        """The signature of the function of a procedure or method, after its keyword"""
        static = self.static(x)
        first = "connection: &%s::Connection" % CRATE if static else "&self"
        params = [first] + [self._parameter(p) for p in self.parameters(x)]
        return "%s(%s) -> %s::Result<%s>" % (
            self.language.parse_name(x.name),
            ", ".join(params),
            CRATE,
            self.type(x.return_type),
        )

    def generated(self, member):
        """Whether the stubs have a member, which they leave out for a type the client has no
        form for"""
        try:
            if isinstance(member, (Property, ClassProperty)):
                self.property_signatures(member)
            else:
                self.signature(member)
        except Unsupported:
            return False
        return True

    def parameters(self, x):
        """The parameters of a procedure or method that its signature names"""
        if isinstance(x, ClassMethod):
            return x.parameters[1:]
        return x.parameters

    def property_signatures(self, x):
        member_name = self.language.member_name
        signatures = []
        if x.getter is not None:
            signatures.append(
                "%s(&self) -> %s::Result<%s>"
                % (member_name(x.name), CRATE, self.type(x.type))
            )
        if x.setter is not None:
            value = x.setter.parameters[-1]
            signatures.append(
                "%s(&self, %s) -> %s::Result<()>"
                % (member_name(x.name, True), self._parameter(value), CRATE)
            )
        return signatures

    def static(self, x):
        return isinstance(x, ClassStaticMethod)

    def default_text(self, p):
        if not p.has_default_value:
            return ""
        if p.default_value is None:
            return " Defaults to null, which ``None`` passes."
        return " Defaults to ``%s``, which ``None`` passes." % (
            self.language.default_value(p.default_value, p.type)
        )

    def _alias(self, exception):
        return self.language.exception_alias(
            exception.service_name, exception.name, exception.mapped_type
        )

    @staticmethod
    def exception_type_name(name):
        return exception_type_name(name)

    def has_type(self, exception):
        """Whether the client has a type for an exception"""
        return self._alias(exception) is None

    def raised_as(self, exception):
        if not self.has_type(exception):
            return (
                "The client returns ``Error::Stream`` for this exception, and has no "
                "type for it."
            )
        return (
            "Returned in a ``krpc::Error``, which ``error.is::<%s>()`` matches and "
            "``error.downcast::<%s>()`` converts."
            % ((exception_type_name(exception.name),) * 2)
        )

    def field_name(self, name):
        return self.language.parse_name(name)

    def _flags(self, obj):
        return self.services[obj.service_name].enumerations[obj.enum_name].flags

    def ref(self, obj):
        if isinstance(obj, Service):
            return "%s::%s" % (crate_path(obj.name), type_name(obj.name))
        module = crate_path(obj.service_name)
        name = self.language.parse_name
        functions = (Procedure, Property, ClassMethod, ClassStaticMethod, ClassProperty)
        if isinstance(obj, functions):
            owner = (
                obj.service_name
                if isinstance(obj, (Procedure, Property))
                else obj.class_name
            )
            setter = getattr(obj, "getter", True) is None
            member = self.language.member_name(obj.name, setter)
            return "%s::%s::%s" % (module, type_name(owner), member)
        if isinstance(obj, EnumerationValue):
            value = self.enumeration_value_name(obj.name, self._flags(obj))
            return "%s::%s::%s" % (module, type_name(obj.enum_name), value)
        if isinstance(obj, StructField):
            return "%s::%s::%s" % (module, type_name(obj.struct_name), name(obj.name))
        if isinstance(obj, ExceptionNode):
            return "%s::%s" % (module, exception_type_name(obj.name))
        return "%s::%s" % (module, type_name(obj.name))

    # A property is a getter and a setter, each a function of its own
    separate_accessors = True

    def see(self, obj):
        if isinstance(obj, ExceptionNode) and not self.has_type(obj):
            return "``Error::Stream``"
        return ":%s:`~%s`" % (self.role(obj), self.ref(obj))

    def see_service(self, service):
        return self.see(service)

    def role(self, obj):
        if isinstance(obj, (Service, Class, Struct, ExceptionNode)):
            role = "struct"
        elif isinstance(obj, Enumeration):
            role = "struct" if obj.flags else "enum"
        elif isinstance(
            obj, (Procedure, Property, ClassMethod, ClassStaticMethod, ClassProperty)
        ):
            role = "fn"
        elif isinstance(obj, EnumerationValue):
            role = "const" if self._flags(obj) else "variant"
        elif isinstance(obj, StructField):
            role = "field"
        else:
            raise RuntimeError(str(obj))
        return "rust:" + role

    @staticmethod
    def paramref(name):
        return "*%s*" % RustDomain.language.parse_parameter_name(name)
