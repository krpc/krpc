import json
import tempfile
import unittest
from importlib.resources import files
from typing import TYPE_CHECKING

from ..definitions import Definitions
from ..docgen import process_file
from ..docgen.domain import Domain
from ..docgen.nodes import Service, link_class_bases, without_id
from . import fixtures as fx
from .clientgentest import documented_enumeration, without
from .golden import check_golden

# A mixin, so that the base class is not collected as a test case of its own
if TYPE_CHECKING:
    _Base = unittest.TestCase
else:
    _Base = object


class DocGenTestCase(_Base):
    language: str
    domain: type[Domain]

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

    def generate(self, service_name, defs):
        def sort(member):
            return member.fullname

        definitions = Definitions(defs)

        services = {
            name: Service(
                name,
                sort=sort,
                types=definitions.types,
                **without_id(info),
            )
            for name, info in definitions.services.items()
        }
        link_class_bases(services)

        rst_content = [
            ".. default-domain:: {{ domain.sphinxname }}",
            ".. highlight:: {{ domain.highlight }}",
            "",
            "{{ domain.currentmodule('%s') }}" % service_name,
            "{% import domain.macros as macros with context %}",
            "",
            "{{ macros.service(services['%s']) }}" % service_name,
        ]
        for cls in definitions.services[service_name]["classes"].keys():
            rst_content.append(
                "{{ macros.class(services['%s'].classes['%s']) }}" % (service_name, cls)
            )
        for enm in definitions.services[service_name]["enumerations"].keys():
            rst_content.append(
                "{{ macros.enumeration(services['%s'].enumerations['%s']) }}"
                % (service_name, enm)
            )
        for struct in definitions.services[service_name].get("structs", {}).keys():
            rst_content.append(
                "{{ macros.struct(services['%s'].structs['%s']) }}"
                % (service_name, struct)
            )
        for exn in definitions.services[service_name]["exceptions"].keys():
            rst_content.append(
                "{{ macros.exception(services['%s'].exceptions['%s']) }}"
                % (service_name, exn)
            )

        path = tempfile.mktemp()
        with open(path, "w") as fp:
            fp.write("\n".join(rst_content))

        macros = str(files("krpctools.docgen").joinpath("%s.tmpl" % self.language))
        domain = self.domain(macros)

        content, _ = process_file(domain, services, path)
        return content

    def run_test(self, service_name, name, deps=()):
        actual = self.generate(service_name, self.load_with_deps(name, deps))
        check_golden(self, "docgen-%s-%s.rst" % (name, self.language), actual)

        # A service may be defined after one that uses its types, so the definitions in the
        # reverse order have to generate the same thing
        defs = self.load_with_deps(name, deps)
        self.assertEqual(actual, self.generate(service_name, list(reversed(defs))))

    def test_empty(self):
        self.run_test("EmptyService", "Empty")

    def test_test_service(self):
        # The test service depends on KRPC, whose definitions its documentation links to
        self.run_test("TestService", "TestService", deps=["KRPC"])

    def test_krpc(self):
        # The KRPC service has mapped exceptions, exceptions with no native type in some
        # languages, and the exception a removed stream raises
        self.run_test("KRPC", "KRPC")

    def test_ordering(self):
        self.run_test("ServiceA", "Ordering")

    def test_required_mods(self):
        self.run_test("ModsService", "RequiredMods")

    def test_mods_the_whole_service_requires(self):
        # A mod service's page describes its mod, so its members leave the mod out
        defs = self.load("RequiredMods")
        (service,) = defs
        accessors = [
            accessor
            for prop in service["properties"]
            if prop["name"] != "Available"
            for accessor in (prop["getter"], prop["setter"])
            if accessor is not None
        ]
        for info in service["procedures"] + accessors:
            info["required_mods"] = [{"mods": ["ModA"]}]
        self.assertNotIn("|mod ModA|", self.generate("ModsService", defs))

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

    def test_internal_procedure(self):
        # An internal procedure is for client libraries only, so it is left out of the docs
        doc = "<doc><summary>A procedure.</summary></doc>"
        service = fx.service(
            "ServiceA",
            1,
            procedures=[
                fx.procedure("Concealed", 2, documentation=doc, internal=True),
                fx.procedure("Visible", 1, documentation=doc),
            ],
        )
        content = self.generate("ServiceA", [service]).lower()
        self.assertIn("visible", content)
        self.assertNotIn("concealed", content)

    def test_invalid_documentation_markup(self):
        for summary, problem in [
            ("<math>\\foo{x}</math>", "unsupported command '\\foo'"),
            ("<unit>m/s^q</unit>", "'q' has no Unicode superscript form"),
            ("<math>{x</math>", "unbalanced '{'"),
            ("<bogus>y</bogus>", "unknown tag 'bogus'"),
        ]:
            with self.assertRaises(RuntimeError) as cm:
                self.generate("BadService", documented_enumeration(summary))
            self.assertIn(problem, str(cm.exception))
            self.assertIn(summary, str(cm.exception))
