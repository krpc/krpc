import unittest

from krpc.types import Types

from ..definitions import Definitions, calls
from . import fixtures as fx


def enumeration(*values):
    return fx.enumeration("Mode", 1, [fx.value(name, value) for name, value in values])


class TestDefinitions(unittest.TestCase):
    def setUp(self):
        string = fx.typ("string")
        thing = fx.cls(
            "Thing",
            1,
            methods=[fx.procedure("Frob", 2, [], string, "Thing_Frob")],
            properties=[
                fx.prop(
                    "Name",
                    string,
                    getter=fx.accessor("Thing_get_Name", 3),
                    setter=fx.accessor("Thing_set_Name", 4),
                )
            ],
        )
        self.definitions = Definitions(
            [
                fx.service(
                    "ServiceA",
                    1,
                    procedures=[fx.procedure("Run", 1)],
                    classes=[thing],
                    enumerations=[enumeration(("Slow", 0), ("Fast", 1))],
                    exceptions=[fx.exception("Failure", 1)],
                )
            ]
        )

    def test_members_by_group(self):
        # The service and each class hold their members by name, in the groups of the tree
        service = self.definitions.services["ServiceA"]
        self.assertEqual(["Run"], list(service["procedures"]))
        thing = service["classes"]["Thing"]
        self.assertEqual(["Frob"], list(thing["methods"]))
        self.assertEqual(["Name"], list(thing["properties"]))
        self.assertEqual(
            "Thing_set_Name", thing["properties"]["Name"]["setter"]["procedure"]
        )

    def test_calls(self):
        # Each procedure as a call reaches it, by the name a call gives it
        procedures = calls("ServiceA", self.definitions.services["ServiceA"])
        self.assertEqual(
            ["Run", "Thing_Frob", "Thing_get_Name", "Thing_set_Name"],
            list(procedures),
        )
        kinds = [(x["kind"], x["class"], x["member"]) for x in procedures.values()]
        self.assertEqual(
            [
                ("procedure", None, "Run"),
                ("method", "Thing", "Frob"),
                ("getter", "Thing", "Name"),
                ("setter", "Thing", "Name"),
            ],
            kinds,
        )
        # A member of a class takes its instance first, and a setter its value last
        setter = procedures["Thing_set_Name"]
        self.assertEqual(["this", "value"], [x["name"] for x in setter["parameters"]])
        self.assertEqual(
            {"code": "CLASS", "service": "ServiceA", "name": "Thing"},
            setter["parameters"][0]["type"],
        )

    def test_enumeration_values_are_registered(self):
        typ = self.definitions.types.enumeration_type("ServiceA", "Mode")
        # The enumeration type is created at run time
        self.assertEqual(1, typ.python_type.Fast.value)

    def test_class_is_registered(self):
        self.assertEqual(
            "Thing",
            self.definitions.types.class_type("ServiceA", "Thing").python_type.__name__,
        )

    def test_as_type(self):
        typ = self.definitions.as_type(
            {"code": "ENUMERATION", "service": "ServiceA", "name": "Mode"}
        )
        self.assertEqual(
            self.definitions.types.enumeration_type("ServiceA", "Mode"), typ
        )

    def test_a_run_has_a_registry_of_its_own(self):
        # Registering the same enumeration twice in one registry raises, so generating from
        # two sets of definitions in one process must not share one
        other = Definitions(
            [fx.service("ServiceA", 1, enumerations=[enumeration(("Slow", 0))])]
        )
        self.assertNotEqual(self.definitions.types, other.types)
        self.assertFalse(
            hasattr(
                other.types.enumeration_type("ServiceA", "Mode").python_type, "Fast"
            )
        )

    def test_collection_types_are_innermost_first(self):
        types = Types()
        pair = types.tuple_type(types.sint32_type, types.string_type)
        listing = types.list_type(pair)
        mapping = types.dictionary_type(types.string_type, listing)
        self.assertEqual(
            [pair, listing, mapping],
            Definitions.collection_types([mapping, types.sint32_type, listing]),
        )

    def test_collection_types_are_returned_once(self):
        types = Types()
        listing = types.list_type(types.sint32_type)
        self.assertEqual([listing], Definitions.collection_types([listing, listing]))


if __name__ == "__main__":
    unittest.main()
