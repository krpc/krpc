import unittest

from krpctools.clientgen.csharp import CsharpGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase, bytes_default


def nullable_class(name):
    return fx.class_type("ServiceA", name, nullable=True)


def service_with_a_parameter(type_info):
    holder = fx.struct(
        "Holder", 2, [fx.field("Things", fx.list_type(nullable_class("Thing")))]
    )
    return [
        fx.service(
            "ServiceA",
            1,
            procedures=[fx.procedure("Frob", 1, [fx.parameter("value", type_info)])],
            classes=[fx.cls("Thing", 1)],
            structs=[holder],
        )
    ]


class TestClientGenCsharp(ClientGenTestCase, unittest.TestCase):
    language = "csharp"
    generator = CsharpGenerator

    def test_flags_default(self):
        content = self.generate("FlagsService", self.load("FlagsDefault"))
        self.assertIn(
            "mode = global::KRPC.Client.Services.FlagsService.Mode.Slow | "
            "global::KRPC.Client.Services.FlagsService.Mode.Fast",
            content,
        )

    def test_bytes_default(self):
        # A byte array is not a compile-time constant, so it defaults to null
        content = self.generate("ServiceA", bytes_default())
        self.assertIn("public void Frob (byte[] value = null)", content)
        self.assertIn("value ?? new byte[] { 0xca, 0xfe }", content)

    # A nullable reference-typed position is invisible in the C# type, so the generated stub
    # names it with a spec. Every collection has to reach the positions inside it for that,
    # whether or not a position of its own can hold null.

    def test_nullable_position_inside_a_list(self):
        content = self.generate(
            "ServiceA",
            service_with_a_parameter(fx.list_type(nullable_class("Thing"))),
        )
        self.assertIn("TypeSpec.Null (typeof(global::KRPC.Client", content)

    def test_nullable_position_inside_a_set(self):
        # A set element cannot itself be null, but a value it holds may hold one
        content = self.generate(
            "ServiceA",
            service_with_a_parameter(
                fx.typ("set", types=[fx.struct_type("ServiceA", "Holder")])
            ),
        )
        self.assertIn("TypeSpec.Null (typeof(global::KRPC.Client", content)

    def test_nullable_stream(self):
        # A stream id is a ulong, a value type, so a nullable one takes the nullable form
        nullable_stream = fx.typ("stream", nullable=True)
        service = fx.service(
            "ServiceA",
            1,
            procedures=[
                fx.procedure("GetStream", 1, [], nullable_stream),
                fx.procedure("GetStreams", 2, [], fx.list_type(nullable_stream)),
            ],
        )
        content = self.generate("ServiceA", [service])
        self.assertIn("public ulong? GetStream ()", content)
        self.assertIn("IList<ulong?> GetStreams ()", content)

    def test_service_named_as_a_connection_member(self):
        # Connection.Dispose takes no arguments, so conn.Dispose () would call it in place of
        # the extension method
        content = self.generate("Dispose", [fx.service("Dispose", 1)])
        self.assertIn(
            "Service Dispose_ (this global::KRPC.Client.IConnection connection)",
            content,
        )

    def test_service_named_as_the_class_of_its_accessor(self):
        # The accessor is a method of the class ExtensionMethods, which C# forbids to have a
        # member of its own name
        content = self.generate("ExtensionMethods", [fx.service("ExtensionMethods", 1)])
        self.assertIn(
            "Service ExtensionMethods_ (this global::KRPC.Client.IConnection connection)",
            content,
        )


if __name__ == "__main__":
    unittest.main()
