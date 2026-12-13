from krpc.types import (
    ClassType,
    EnumerationType,
    EventType,
    StructType,
)

from ..lang.go import (
    RUNTIME_SERVICE,
    GoLanguage,
    Unsupported,
    enum_constant,
    exception_type_name,
    is_pointer,
    member_path,
    option_functions,
    option_interface,
    option_type_name,
    package_name,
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


class GoDomain(Domain[GoLanguage]):
    name = "go"
    prettyname = "Go"
    sphinxname = "go"
    highlight = "go"
    codeext = "go"
    language = GoLanguage()

    def __init__(self, macros):
        super().__init__(macros)
        # The option function of each parameter with a default, by service
        self._option_functions = {}

    def currentmodule(self, name):
        super().currentmodule(name)
        self.language.service = name
        # The service's own page registers the package, from the service macro
        return ".. go:package:: %s\n   :no-index:" % package_name(name)

    def raised_as(self, exception):
        alias = self.exception_alias(exception)
        if alias is not None:
            return "Raised as :go:type:`%s`." % alias
        return "Wraps :go:type:`krpc.ServerError`, which ``errors.As`` also matches."

    def exception_alias(self, exception):
        """The runtime type an exception is raised as, which the stubs declare no type for"""
        alias = self.language.exception_alias(
            exception.service_name, exception.name, exception.mapped_type
        )
        if alias is None:
            return None
        return "krpc." + alias.rsplit(".", 1)[-1]

    @staticmethod
    def type_name(name):
        return type_name(name)

    @staticmethod
    def package_name(service):
        return package_name(service)

    @staticmethod
    def exception_type_name(name):
        return exception_type_name(name)

    def parameter_name(self, name):
        return self.language.parse_parameter_name(name)

    def member_name(self, x):
        """The name of a member, escaped as the stubs escape a method of a class"""
        if isinstance(x, (ClassMethod, ClassProperty)):
            return self.language.class_member_name(x.name)
        return x.name

    def accessor_name(self, prop):
        """The name of the getter of a property, or of its setter for a write-only one"""
        if prop.getter is None:
            return "Set" + prop.name
        return self.member_name(prop)

    def _options(self):
        """The option function of each parameter with a default in the current service"""
        if self.module not in self._option_functions:
            self._option_functions[self.module] = self._service_options()
        return self._option_functions[self.module]

    def _service_options(self):
        return option_functions(
            [
                (owner, name, p.name, self.type(p.type))
                for owner, name, p, _ in self._optional_parameters()
            ]
        )

    def service_options(self):
        """The option functions of the current service, each with its signature and the
        members that take it"""
        functions = {}
        parameters = self._optional_parameters()
        interfaces = {option_interface(owner, name) for owner, name, _, _ in parameters}
        for owner, name, p, member in parameters:
            function = self._options()[(owner, name, p.name)]
            entry = functions.setdefault(
                function,
                {
                    "signature": "%s(value %s) %s"
                    % (
                        function,
                        self.type(p.type),
                        option_type_name(function, interfaces),
                    ),
                    "members": [],
                },
            )
            entry["members"].append(self.see(member))
        return [functions[x] for x in sorted(functions)]

    def _optional_parameters(self):
        """Each parameter with a default of a member the pages document, with its owner, the
        member's name and the member"""
        service = self.services[self.module]
        parameters = []
        for member in service.members.values():
            if isinstance(member, Procedure):
                parameters.extend(
                    (None, member.name, p, member) for p in member.parameters
                )
        for cls in service.classes.values():
            for member in cls.own_members.values():
                if isinstance(member, ClassMethod):
                    parameters.extend(
                        (cls.name, self.member_name(member), p, member)
                        for p in member.parameters[1:]
                    )
                elif isinstance(member, ClassStaticMethod):
                    parameters.extend(
                        (cls.name, member.name, p, member) for p in member.parameters
                    )
        return [
            (owner, name, p, member)
            for owner, name, p, member in parameters
            if p.has_default_value and self._generated(member)
        ]

    def _generated(self, member):
        """Whether the pages document a member, which they leave out for a type the client
        has no form for"""
        try:
            for typ in [p.type for p in member.parameters] + [member.return_type]:
                if typ is not None:
                    self.type(typ)
        except Unsupported:
            return False
        return True

    def option(self, x, p):
        """The option function of a parameter of a procedure or method"""
        owner = (
            x.class_name if isinstance(x, (ClassMethod, ClassStaticMethod)) else None
        )
        return self._options()[(owner, self.member_name(x), p.name)]

    def signature(self, name, parameters, return_type, owner="", static=False):
        """The Go signature of a function or method, with the parameters that have defaults
        passed as options"""
        params = ["ctx context.Context"]
        if static:
            params.append("conn *%s" % self.language.runtime("Connection"))
        options = False
        for p in parameters:
            if p.has_default_value:
                options = True
            else:
                params.append(
                    "%s %s" % (self.parameter_name(p.name), self.type(p.type))
                )
        if options:
            params.append("opts ...%s" % option_interface(owner, name))
        if return_type is None:
            result = "error"
        else:
            result = "(%s, error)" % self.type(return_type)
        return "%s(%s) %s" % (name, ", ".join(params), result)

    def property_signatures(self, prop):
        signatures = []
        if prop.getter is not None:
            signatures.append(
                "%s(ctx context.Context) (%s, error)"
                % (self.member_name(prop), self.type(prop.type))
            )
        if prop.setter is not None:
            signatures.append(
                "Set%s(ctx context.Context, value %s) error"
                % (prop.name, self.type(prop.type))
            )
        return signatures

    def default_text(self, x, p):
        if not p.has_default_value:
            return ""
        return " Pass it with ``%s``. Defaults to ``%s``." % (
            self.option(x, p),
            self.default_value(p.default_value, p.type),
        )

    def type_description(self, typ):
        named = (ClassType, EnumerationType, StructType)
        if isinstance(typ, named):
            ref = ":go:type:`~%s.%s`" % (
                package_name(typ.protobuf_type.service),
                type_name(typ.protobuf_type.name),
            )
            if is_pointer(typ):
                return "pointer to %s, nil for null" % ref
            return ref
        if isinstance(typ, EventType):
            return ":go:type:`~krpc.Event`"
        return "``%s``" % self.type(typ)

    def _go_ref(self, obj):
        """The name of an object within its package"""
        if isinstance(obj, Procedure):
            return member_path("service", None, obj.name)
        if isinstance(obj, Property):
            return member_path("service", None, self.accessor_name(obj))
        if isinstance(obj, ClassStaticMethod):
            return member_path("static", obj.class_name, obj.name)
        if isinstance(obj, ClassMethod):
            return member_path("method", obj.class_name, self.member_name(obj))
        if isinstance(obj, ClassProperty):
            return member_path("method", obj.class_name, self.accessor_name(obj))
        if isinstance(obj, EnumerationValue):
            return enum_constant(obj.enum_name, obj.name)
        if isinstance(obj, StructField):
            return type_name(obj.struct_name) + "." + obj.name
        if isinstance(obj, ExceptionNode):
            return exception_type_name(obj.name)
        if isinstance(obj, (Class, Enumeration, Struct)):
            return type_name(obj.name)
        return obj.name

    def ref(self, obj):
        if isinstance(obj, ExceptionNode):
            alias = self.exception_alias(obj)
            if alias is not None:
                return alias
        service = obj.service_name if not isinstance(obj, Service) else obj.name
        return "%s.%s" % (package_name(service), self._go_ref(obj))

    # A property is a getter Name and a setter SetName
    separate_accessors = True

    def see(self, obj):
        if isinstance(obj, Service):
            return self.see_service(obj)
        return ":%s:`~%s`" % (self.role(obj), self.ref(obj))

    def see_service(self, service):
        return ":go:pkg:`%s`" % package_name(service.name)

    def role(self, obj):
        if isinstance(obj, (Procedure, Property, ClassMethod, ClassProperty)):
            return "go:meth"
        if isinstance(obj, ClassStaticMethod):
            return "go:func"
        if isinstance(obj, EnumerationValue):
            return "go:const"
        if isinstance(obj, StructField):
            return "go:field"
        if isinstance(obj, (Class, Enumeration, Struct, ExceptionNode)):
            return "go:type"
        raise RuntimeError(str(obj))

    @staticmethod
    def paramref(name):
        return "*%s*" % GoDomain.language.parse_parameter_name(name)

    def runtime_service(self):
        return self.language.service == RUNTIME_SERVICE
