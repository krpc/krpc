import unittest

from krpctools.clientgen.cpp import CppGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase, bytes_default


class TestClientGenCpp(ClientGenTestCase, unittest.TestCase):
    language = "cpp"
    generator = CppGenerator

    def test_flags_default(self):
        content = self.generate("FlagsService", self.load("FlagsDefault"))
        self.assertIn(
            "mode = ::krpc::services::FlagsService::Mode::slow"
            " | ::krpc::services::FlagsService::Mode::fast",
            content,
        )

    def test_bytes_default(self):
        content = self.generate("ServiceA", bytes_default())
        self.assertIn('::std::string value = ::std::string("\\xca\\xfe", 2)', content)

    def test_invoke_returns(self):
        # A nullable stream or event is invoked with the same Returns kind as a non-nullable one
        def procedure(name, pid, kind, nullable):
            return fx.procedure(name, pid, [], fx.typ(kind, nullable=nullable))

        service = fx.service(
            "ServiceA",
            1,
            procedures=[
                procedure("GetEvent", 1, "event", False),
                procedure("GetNullableEvent", 2, "event", True),
                procedure("GetNullableStream", 4, "stream", True),
                procedure("GetStream", 3, "stream", False),
                procedure("GetValue", 5, "sint32", True),
            ],
        )
        actual = self.generate("ServiceA", [service])
        for name, returns in (
            ("GetEvent", "stream"),
            ("GetNullableEvent", "stream"),
            ("GetStream", "stream"),
            ("GetNullableStream", "stream"),
            ("GetValue", "value"),
        ):
            self.assertIn(
                'invoke("ServiceA", "%s", {}, ::krpc::Connection::Returns::%s);'
                % (name, returns),
                actual,
            )
        self.assertIn("::std::optional<::krpc::Event>", actual)
        self.assertIn("::std::optional<::std::uint64_t>", actual)

    def test_includes_the_services_it_uses(self):
        # ServiceA uses an enumeration of ServiceB only
        includes = {"ServiceB": "b/service_b.hpp", "ServiceC": "c/service_c.hpp"}
        actual = self.generate("ServiceA", self.load("Ordering"), includes)
        self.assertIn("#include <b/service_b.hpp>\n", actual)
        self.assertNotIn("service_c", actual)

    def test_helper_apart_from_a_derived_class_member(self):
        # Circle's AreaCall would hide the call helper of Shape's Area named area_call
        def method(pid, cls, name):
            return fx.procedure(name, pid, [], fx.typ("double"), cls + "_" + name)

        shape = fx.cls("Shape", 1, methods=[method(1, "Shape", "Area")])
        circle = fx.cls(
            "Circle",
            2,
            ("ServiceA", "Shape"),
            methods=[method(2, "Circle", "AreaCall")],
        )
        service = fx.service("ServiceA", 1, classes=[circle, shape])
        actual = self.generate("ServiceA", [service])
        self.assertIn("::krpc::Call<double> area__call();", actual)
        self.assertNotIn("::krpc::Call<double> area_call();", actual)

    def test_service_whose_include_is_not_provided(self):
        with self.assertRaises(RuntimeError) as cm:
            self.generate("ServiceA", self.load("Ordering"), {})
        self.assertIn("ServiceB", str(cm.exception))


if __name__ == "__main__":
    unittest.main()
