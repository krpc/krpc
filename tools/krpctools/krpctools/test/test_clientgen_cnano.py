import unittest

from krpctools.clientgen.cnano import CnanoGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase


def _list_of_class(name, class_name):
    return fx.parameter(name, fx.list_type(fx.class_type("ServiceA", class_name)))


class TestClientGenCNano(ClientGenTestCase, unittest.TestCase):
    language = "cnano"
    generator = CnanoGenerator

    def test_collections_of_different_classes_share_one_struct(self):
        # Every class is a krpc_object_t in C, so a list of one class and a list of another
        # are the same struct, which can only be declared once
        frob = fx.procedure(
            "Frob",
            1,
            [_list_of_class("things", "Thing"), _list_of_class("widgets", "Widget")],
        )
        classes = [fx.cls("Thing", 1), fx.cls("Widget", 2)]
        defs = [fx.service("ServiceA", 1, procedures=[frob], classes=classes)]
        self.assertEqual(
            1, self.generate("ServiceA", defs).count("struct krpc_list_object_s {")
        )

    def test_includes_the_services_it_uses(self):
        # ServiceA uses an enumeration of ServiceB only
        includes = {"ServiceB": "b/service_b.h", "ServiceC": "c/service_c.h"}
        actual = self.generate("ServiceA", self.load("Ordering"), includes)
        self.assertIn("#include <b/service_b.h>\n", actual)
        self.assertNotIn("service_c", actual)

    def test_service_whose_include_is_not_provided(self):
        with self.assertRaises(RuntimeError) as cm:
            self.generate("ServiceA", self.load("Ordering"), {})
        self.assertIn("ServiceB", str(cm.exception))

    def test_struct_of_a_service_that_is_not_defined(self):
        # The codec of a structure is generated from its fields, which are in the definitions
        # of the service that defines it
        thing = fx.parameter("thing", fx.struct_type("ServiceB", "Thing"))
        service = fx.service(
            "ServiceA", 1, procedures=[fx.procedure("Frob", 1, [thing])]
        )
        with self.assertRaises(RuntimeError) as cm:
            self.generate("ServiceA", [service])
        self.assertIn("ServiceB.Thing", str(cm.exception))

    def test_service_named_as_a_library_prefix(self):
        # The enumeration value macros of a service Error would start as the library's
        # KRPC_ERROR_ macros do
        mode = fx.enumeration("Mode", 1, [fx.value("Connection", 0)])
        service = fx.service("Error", 1, enumerations=[mode])
        content = self.generate("Error", [service])
        self.assertIn("KRPC_ERROR__MODE_CONNECTION = 0", content)


if __name__ == "__main__":
    unittest.main()
