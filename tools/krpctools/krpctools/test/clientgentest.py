import json
import unittest
import warnings
from importlib.resources import files
from typing import TYPE_CHECKING

from ..clientgen.docparser import DocumentationMarkupWarning
from ..clientgen.generator import Generator
from ..definitions import Definitions
from . import fixtures as fx
from .golden import check_golden

# A mixin, so that the base class is not collected as a test case of its own
if TYPE_CHECKING:
    _Base = unittest.TestCase
else:
    _Base = object


def _services(value):
    """The names of the services that definitions define or refer to"""
    if isinstance(value, list):
        return set().union(*map(_services, value))
    if not isinstance(value, dict):
        return set()
    names = set().union(*map(_services, value.values()))
    if isinstance(value.get("service"), str):
        names.add(value["service"])
    return names


def documented_enumeration(summary):
    """A service holding one enumeration, whose value has the given summary"""
    doc = "<doc><summary>%s</summary></doc>" % summary
    return [
        fx.service(
            "BadService",
            1,
            enumerations=[fx.enumeration("Mode", 1, [fx.value("A", 0, doc)])],
        )
    ]


def bytes_default():
    """A service holding one procedure, whose bytes parameter defaults to 0xca 0xfe"""
    return [
        fx.service(
            "ServiceA",
            1,
            procedures=[
                fx.procedure(
                    "Frob", 1, [fx.parameter("value", fx.typ("bytes"), "Asr+")]
                )
            ],
        )
    ]


def without(defs, name):
    """The definitions with the named service left out"""
    return [x for x in defs if x["name"] != name]


def has_member(content, member):
    """Whether generated code for ServiceB.Ring has a stub for a member, given in lower case"""
    content = content.lower()
    return "ring_%s" % member in content or "%s(" % member in content


def class_hierarchy():
    """ServiceA.Shape, ServiceA.Circle derived from it, and ServiceB.Ring derived from
    ServiceA.Circle. Each class has the members of its base, and one of its own."""

    def cls(cid, service, name, base, own):
        string = fx.typ("string")
        methods = []
        properties = []
        number = 0
        for member in own:
            number += 1
            if member == "Name":
                properties.append(
                    fx.prop(
                        "Name",
                        string,
                        getter=fx.accessor(name + "_get_Name", number),
                        setter=fx.accessor(name + "_set_Name", number + 1),
                    )
                )
                number += 1
            else:
                methods.append(
                    fx.procedure(member, number, [], string, name + "_" + member)
                )
        return fx.cls(name, cid, base, methods, properties=properties)

    return [
        fx.service(
            "ServiceA",
            1,
            classes=[
                cls(1, "ServiceA", "Shape", None, ["Name", "Describe"]),
                cls(
                    2,
                    "ServiceA",
                    "Circle",
                    ("ServiceA", "Shape"),
                    ["Name", "Describe", "Radius"],
                ),
            ],
        ),
        fx.service(
            "ServiceB",
            2,
            classes=[
                cls(
                    1,
                    "ServiceB",
                    "Ring",
                    ("ServiceA", "Circle"),
                    ["Name", "Describe", "Radius", "Width"],
                )
            ],
        ),
    ]


class ClientGenTestCase(_Base):
    language: str
    generator: type[Generator]
    # Whether a test includes each other service by its name, as the C++ and C nano
    # generators need. The Python generator has a default module for each service instead
    include_services = True

    def generate(self, service_name, defs, includes=None):
        macro_template = (
            files("krpctools.clientgen")
            .joinpath(self.language + ".tmpl")
            .read_text(encoding="utf-8")
        )
        if includes is None:
            includes = (
                {name: name for name in _services(defs)}
                if self.include_services
                else {}
            )
        g = self.generator(macro_template, service_name, Definitions(defs), includes)
        return g.generate()

    @staticmethod
    def load(name):
        return json.loads(
            files("krpctools.test").joinpath(name + ".json").read_text(encoding="utf-8")
        )

    @classmethod
    def load_with_deps(cls, name, deps):
        """The definitions in the named file, along with those of the services it depends on"""
        defs = []
        for dep in [*deps, name]:
            defs.extend(cls.load(dep))
        return defs

    def run_test(self, service_name, name, deps=()):
        defs = self.load_with_deps(name, deps)
        actual = self.generate(service_name, defs)
        check_golden(self, "clientgen-%s-%s.txt" % (name, self.language), actual)

        # A service may be defined after one that uses its types, so the definitions in the
        # reverse order have to generate the same thing
        self.assertEqual(actual, self.generate(service_name, list(reversed(defs))))

    def test_empty(self):
        self.run_test("EmptyService", "Empty")

    def test_test_service(self):
        # The test service depends on KRPC, whose definitions its documentation links to
        self.run_test("TestService", "TestService", deps=["KRPC"])

    def test_krpc(self):
        self.run_test("KRPC", "KRPC")

    def test_deprecated_service(self):
        self.run_test("DeprecatedService", "DeprecatedService")

    def test_ordering(self):
        self.run_test("ServiceA", "Ordering")

    def test_struct_of_the_same_name_in_another_service(self):
        # A field whose type is a structure of the same name in another service refers to
        # that one, not to the structure that holds it
        other = fx.field("Other", fx.struct_type("ServiceB", "Thing"))
        service = fx.service("ServiceA", 1, structs=[fx.struct("Thing", 1, [other])])
        other = fx.service("ServiceB", 2, structs=[fx.struct("Thing", 1)])
        self.generate("ServiceA", [service, other])

    def test_class_hierarchy(self):
        defs = class_hierarchy()
        self.generate("ServiceA", defs)
        content = self.generate("ServiceB", defs)
        self.assertTrue(has_member(content, "width"))
        if self.language != "cnano":
            self.assertFalse(has_member(content, "describe"))
            self.assertFalse(has_member(content, "radius"))
            self.assertFalse(has_member(content, "get_name"))

    def test_base_in_a_service_that_is_not_defined(self):
        defs = without(class_hierarchy(), "ServiceA")
        with self.assertRaisesRegex(RuntimeError, "definitions of service ServiceA"):
            self.generate("ServiceB", defs)

    def test_internal_procedure(self):
        # An internal procedure is for client libraries only, so its stub is left out
        service = fx.service(
            "ServiceA",
            1,
            procedures=[
                fx.procedure("Concealed", 2, internal=True),
                fx.procedure("Visible", 1),
            ],
        )
        content = self.generate("ServiceA", [service]).lower()
        self.assertIn("visible", content)
        self.assertNotIn("concealed", content)

    def test_service_that_is_not_defined(self):
        defs = without(self.load("Ordering"), "ServiceB")
        with self.assertRaises(RuntimeError) as cm:
            self.generate("ServiceA", defs)
        self.assertIn("ServiceA.Frob parameter mode", str(cm.exception))
        self.assertIn("ServiceB", str(cm.exception))

    def test_value_the_enumeration_does_not_declare(self):
        with self.assertRaises(RuntimeError) as cm:
            self.generate("BadService", self.load("UndeclaredEnumValue"))
        self.assertIn("BadService.Frob parameter mode", str(cm.exception))
        self.assertIn("7 is not a valid Mode", str(cm.exception))

    def test_cref_the_definitions_do_not_define(self):
        # A cref to a service the generator was not given is rendered as written, with a warning
        with warnings.catch_warnings(record=True) as caught:
            warnings.simplefilter("always")
            actual = self.generate(
                "BadService",
                documented_enumeration('See <see cref="T:Elsewhere.Thing" />.'),
            )
        self.assertTrue(
            any("unknown cref 'T:Elsewhere.Thing'" in str(w.message) for w in caught)
        )
        if self.language == "csharp":
            self.assertIn('See <see cref="T:Elsewhere.Thing" />.', actual)
        else:
            self.assertIn("See Elsewhere.Thing.", actual)

    def test_invalid_documentation_markup(self):
        # Invalid markup is rendered as text, with a warning for each problem
        with warnings.catch_warnings(record=True) as caught:
            warnings.simplefilter("always")
            actual = self.generate(
                "BadService",
                documented_enumeration(
                    "Rate in <unit>m/s^q</unit>, <math>\\foo{x}</math> and <bogus>y</bogus>."
                ),
            )
        self.assertIn("Rate in m/s^q, foo{x} and ", actual)
        messages = {str(w.message) for w in caught}
        self.assertTrue(all(w.category is DocumentationMarkupWarning for w in caught))
        problems = [
            "'q' has no Unicode superscript form",
            "unsupported command '\\foo'",
        ]
        # C# documentation keeps its XML, so an unknown tag reaches it as written
        if self.language != "csharp":
            self.assertIn("foo{x} and y.", actual)
            problems.append("unknown tag 'bogus'")
        for problem in problems:
            self.assertTrue(
                any(problem in message for message in messages), (problem, messages)
            )
