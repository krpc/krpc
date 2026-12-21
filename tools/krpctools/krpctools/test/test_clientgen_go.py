import unittest

from krpctools.clientgen.go import GoGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase


class TestClientGenGo(ClientGenTestCase, unittest.TestCase):
    language = "go"
    generator = GoGenerator
    include_services = False

    def test_options(self):
        defs = self.load_with_deps("TestService", ["KRPC"])
        actual = self.generate("TestService", defs)
        # An option per parameter name, implementing the interface of each procedure
        self.assertIn("func WithDivisor(value int32) DivisorOption {", actual)
        self.assertIn("func (o DivisorOption) counterArg() krpc.Argument {", actual)
        self.assertIn(
            "func (s *Service) Counter(ctx context.Context, opts ...CounterOption) "
            "(int32, error) {",
            actual,
        )

    def test_include_names_a_package(self):
        fields = [
            fx.field(name, fx.struct_type(name, "Thing"))
            for name in ("Other", "Path", "SpaceCenter", "KSA")
        ]
        defs = [
            fx.service("Main", 1, structs=[fx.struct("Thing", 1, fields)]),
            fx.service("Other", 2, structs=[fx.struct("Thing", 1)]),
            fx.service("Path", 3, structs=[fx.struct("Thing", 1)]),
            fx.service("SpaceCenter", 4, structs=[fx.struct("Thing", 1)]),
            fx.service("KSA", 5, structs=[fx.struct("Thing", 1)]),
        ]
        includes = {"Other": "example.com/mymod/other", "Path": "path/path.go"}
        actual = self.generate("Main", defs, includes)
        self.assertIn('\t"example.com/mymod/other"\n', actual)
        self.assertIn('\t"github.com/krpc/krpc-go/path"\n', actual)
        # A KSP service with no include takes the package it ships in
        self.assertIn('\t"github.com/krpc/krpc-go/ksp/spacecenter"\n', actual)
        # The stubs of kRPC for KSA ship as a module of their own, under ksa
        self.assertIn('\t"github.com/krpc/krpc-go/ksa/ksa"\n', actual)

    def test_member_hiding_an_object_method(self):
        # An instance member named as a method of krpc.Object would hide it, and one named as
        # the base class would clash with the field the class embeds. A static method is a
        # package function, which hides nothing.
        string = fx.typ("string")
        for name, kind, fails in (
            ("IsNull", "method", "krpc.Object"),
            ("String", "property", "krpc.Object"),
            ("Base", "property", "base class"),
            ("IsNull", "static_method", None),
        ):
            methods, static_methods, properties = [], [], []
            if kind == "property":
                getter = fx.accessor("Thing_get_" + name, 1)
                properties.append(fx.prop(name, string, getter))
            elif kind == "method":
                methods.append(fx.procedure(name, 1, [], string, "Thing_" + name))
            else:
                procedure = "Thing_static_" + name
                static_methods.append(fx.procedure(name, 1, [], string, procedure))
            thing = fx.cls(
                "Thing",
                1,
                ("Main", "Base"),
                methods=methods,
                static_methods=static_methods,
                properties=properties,
            )
            defs = [fx.service("Main", 1, classes=[thing, fx.cls("Base", 2)])]
            with self.subTest((name, kind)):
                if fails:
                    with self.assertRaisesRegex(RuntimeError, fails):
                        self.generate("Main", defs)
                else:
                    self.assertIn("func ThingIsNull(", self.generate("Main", defs))

    def test_struct_field_named_equal(self):
        # The field would clash with the structure's Equal method
        thing = fx.struct("Thing", 1, [fx.field("Equal", fx.typ("bool"))])
        with self.assertRaisesRegex(RuntimeError, "Equal method"):
            self.generate("Main", [fx.service("Main", 1, structs=[thing])])

    def test_option_type_named_as_an_option_interface(self):
        # The option of a parameter divisor and the option interface of a procedure Divisor
        # would both be DivisorOption
        divisor = fx.parameter("divisor", fx.typ("sint32"), "AA==")
        procedure = fx.procedure("Divisor", 1, [divisor], fx.typ("sint32"))
        actual = self.generate("Main", [fx.service("Main", 1, procedures=[procedure])])
        self.assertIn("type DivisorOption interface {", actual)
        self.assertIn("func WithDivisor(value int32) Divisor_Option {", actual)

    def test_exception_named_as_another_type(self):
        # FooException and FooError both have the error type FooError
        exceptions = [fx.exception("FooException", 1), fx.exception("FooError", 2)]
        with self.assertRaisesRegex(RuntimeError, "FooError"):
            self.generate("Main", [fx.service("Main", 1, exceptions=exceptions)])

    def test_two_option_interfaces_with_one_name(self):
        # The procedure VesselFlight and the method Vessel.Flight both have the option
        # interface VesselFlightOption
        option = fx.parameter("x", fx.typ("sint32"), "AA==")
        procedure = fx.procedure("VesselFlight", 1, [option])
        vessel = fx.cls(
            "Vessel",
            1,
            methods=[fx.procedure("Flight", 2, [option], None, "Vessel_Flight")],
        )
        defs = [fx.service("Main", 1, procedures=[procedure], classes=[vessel])]
        with self.assertRaisesRegex(RuntimeError, "VesselFlightOption"):
            self.generate("Main", defs)

    def test_runtime_package(self):
        # The KRPC service's stubs are in the runtime's package, which names its own types
        # unqualified
        actual = self.generate("KRPC", self.load("KRPC"))
        self.assertIn("package krpc\n", actual)
        self.assertNotIn("krpc.", actual.replace("package krpc", ""))


if __name__ == "__main__":
    unittest.main()
