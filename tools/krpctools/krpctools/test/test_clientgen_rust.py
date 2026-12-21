import unittest
from importlib.resources import files

from krpctools.clientgen.rust import RustGenerator
from krpctools.definitions import Definitions
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase


class TestClientGenRust(ClientGenTestCase, unittest.TestCase):
    language = "rust"
    generator = RustGenerator
    include_services = False

    def test_options(self):
        defs = self.load_with_deps("TestService", ["KRPC"])
        actual = self.generate("TestService", defs)
        # A member makes its call and blocks, and a parameter with a default is an Option
        self.assertIn(
            "pub fn counter(&self, id: ::std::option::Option<&str>, "
            "divisor: ::std::option::Option<i32>) -> krpc::Result<i32> {",
            actual,
        )
        self.assertIn(
            "krpc::__private::codec::arg_default(1, divisor.as_ref(),", actual
        )
        # The _call form takes the same parameters, and has no _stream form beside it
        self.assertIn("pub fn counter_call(&self, id:", actual)
        self.assertNotIn("pub fn counter_stream(", actual)

    def test_client_module(self):
        # Stubs name the client's crate as krpc by default
        actual = self.generate("KRPC", self.load("KRPC"))
        self.assertIn("pub struct Krpc {\n    connection: krpc::Connection,\n}", actual)
        self.assertNotIn("crate::", actual)

    def test_crate_module(self):
        # The stubs the client ships are modules of its crate, which names it crate
        macro_template = (
            files("krpctools.clientgen")
            .joinpath("rust.tmpl")
            .read_text(encoding="utf-8")
        )
        g = RustGenerator(macro_template, "KRPC", Definitions(self.load("KRPC")))
        g.client_module = "crate"
        actual = g.generate()
        self.assertIn(
            "pub struct Krpc {\n    connection: crate::Connection,\n}", actual
        )
        self.assertNotIn("krpc::", actual)

    def test_service_in_another_crate(self):
        # The stubs of the services of kRPC for KSA are modules of one crate
        field = fx.field("Thing", fx.struct_type("KSA", "Thing"))
        ksa = fx.service("KSA", 1, structs=[fx.struct("Thing", 1)])
        for service, path in (("KFS", "crate"), ("Main", "krpc_ksa")):
            other = fx.service(service, 2, structs=[fx.struct("Holder", 1, [field])])
            with self.subTest(service):
                self.assertIn(
                    "pub thing: %s::ksa::Thing," % path,
                    self.generate(service, [other, ksa]),
                )


if __name__ == "__main__":
    unittest.main()
