import json
import unittest
import warnings
from importlib.resources import files
from typing import TYPE_CHECKING

from ..clientgen.docparser import DocumentationMarkupWarning
from ..clientgen.generator import Generator
from ..definitions import Definitions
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
    return {
        "BadService": {
            "id": 1,
            "documentation": "",
            "procedures": {},
            "classes": {},
            "enumerations": {
                "Mode": {
                    "id": 1,
                    "documentation": "",
                    "values": [{"name": "A", "value": 0, "documentation": doc}],
                }
            },
            "exceptions": {},
            "structs": {},
        }
    }


def bytes_default():
    """A service holding one procedure, whose bytes parameter defaults to 0xca 0xfe"""
    return {
        "ServiceA": {
            "id": 1,
            "documentation": "",
            "procedures": {
                "Frob": {
                    "id": 1,
                    "parameters": [
                        {
                            "name": "value",
                            "type": {"code": "BYTES"},
                            "default_value": "Asr+",
                        }
                    ],
                    "documentation": "",
                }
            },
            "classes": {},
            "enumerations": {},
            "exceptions": {},
            "structs": {},
        }
    }


def has_member(content, member):
    """Whether generated code for ServiceB.Ring has a stub for a member, given in lower case"""
    content = content.lower()
    return "ring_%s" % member in content or "%s(" % member in content


def class_hierarchy():
    """ServiceA.Shape, ServiceA.Circle derived from it, and ServiceB.Ring derived from
    ServiceA.Circle. Each class has the members of its base, and one of its own."""

    def members(service, cls, own):
        this = {"code": "CLASS", "service": service, "name": cls}
        procedures = {}
        for member in own:
            if member == "Name":
                procedures[cls + "_get_Name"] = {
                    "id": len(procedures) + 1,
                    "parameters": [{"name": "this", "type": this}],
                    "return_type": {"code": "STRING"},
                    "documentation": "",
                }
                procedures[cls + "_set_Name"] = {
                    "id": len(procedures) + 1,
                    "parameters": [
                        {"name": "this", "type": this},
                        {"name": "value", "type": {"code": "STRING"}},
                    ],
                    "documentation": "",
                }
            else:
                procedures[cls + "_" + member] = {
                    "id": len(procedures) + 1,
                    "parameters": [{"name": "this", "type": this}],
                    "return_type": {"code": "STRING"},
                    "documentation": "",
                }
        return procedures

    def service(sid, classes, procedures):
        return {
            "id": sid,
            "documentation": "",
            "procedures": procedures,
            "classes": classes,
            "enumerations": {},
            "exceptions": {},
            "structs": {},
        }

    return {
        "ServiceA": service(
            1,
            {
                "Shape": {"id": 1, "documentation": ""},
                "Circle": {"id": 2, "documentation": "", "base": "ServiceA.Shape"},
            },
            {
                **members("ServiceA", "Shape", ["Name", "Describe"]),
                **members("ServiceA", "Circle", ["Name", "Describe", "Radius"]),
            },
        ),
        "ServiceB": service(
            2,
            {"Ring": {"id": 1, "documentation": "", "base": "ServiceA.Circle"}},
            members("ServiceB", "Ring", ["Name", "Describe", "Radius", "Width"]),
        ),
    }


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
        defs = {}
        for dep in deps:
            defs.update(cls.load(dep))
        defs.update(cls.load(name))
        return defs

    def run_test(self, service_name, name, deps=()):
        defs = self.load_with_deps(name, deps)
        actual = self.generate(service_name, defs)
        check_golden(self, "clientgen-%s-%s.txt" % (name, self.language), actual)

        # A service may be defined after one that uses its types, so the definitions in the
        # reverse order have to generate the same thing
        reversed_defs = dict(reversed(list(defs.items())))
        self.assertEqual(actual, self.generate(service_name, reversed_defs))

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
        struct = {
            "id": 1,
            "documentation": "",
            "fields": [
                {
                    "name": "Other",
                    "type": {"code": "STRUCT", "service": "ServiceB", "name": "Thing"},
                    "documentation": "",
                }
            ],
        }
        service = {
            "id": 1,
            "documentation": "",
            "procedures": {},
            "classes": {},
            "enumerations": {},
            "exceptions": {},
            "structs": {"Thing": struct},
        }
        other = dict(
            service,
            id=2,
            structs={"Thing": {"id": 1, "documentation": "", "fields": []}},
        )
        self.generate("ServiceA", {"ServiceA": service, "ServiceB": other})

    def test_class_hierarchy(self):
        defs = class_hierarchy()
        self.generate("ServiceA", defs)
        content = self.generate("ServiceB", defs)
        self.assertTrue(has_member(content, "width"))
        if self.language in ("python", "csharp", "cpp", "java"):
            self.assertFalse(has_member(content, "describe"))
            self.assertFalse(has_member(content, "radius"))
            self.assertFalse(has_member(content, "get_name"))

    def test_base_in_a_service_that_is_not_defined(self):
        defs = class_hierarchy()
        del defs["ServiceA"]
        with self.assertRaisesRegex(RuntimeError, "definitions of service ServiceA"):
            self.generate("ServiceB", defs)

    def test_internal_procedure(self):
        # An internal procedure is for client libraries only, so its stub is left out
        def procedure(pid, internal):
            info = {"id": pid, "parameters": [], "documentation": ""}
            if internal:
                info["internal"] = True
            return info

        service = {
            "id": 1,
            "documentation": "",
            "procedures": {
                "Visible": procedure(1, False),
                "Concealed": procedure(2, True),
            },
            "classes": {},
            "enumerations": {},
            "exceptions": {},
            "structs": {},
        }
        content = self.generate("ServiceA", {"ServiceA": service}).lower()
        self.assertIn("visible", content)
        self.assertNotIn("concealed", content)

    def test_service_that_is_not_defined(self):
        defs = self.load("Ordering")
        del defs["ServiceB"]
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
