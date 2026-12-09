import importlib
import pkgutil
import types
import unittest

import krpc.ksp
import krpc.services
from krpctools.clientgen.python import SHIPPED_MODULES, PythonGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase, class_hierarchy


class TestClientGenPython(ClientGenTestCase, unittest.TestCase):
    language = "python"
    generator = PythonGenerator
    include_services = False

    def test_shipped_modules_are_the_modules_the_client_ships(self):
        shipped = {}
        for package in (krpc.services, krpc.ksp):
            for info in pkgutil.iter_modules(package.__path__):
                module = importlib.import_module(package.__name__ + "." + info.name)
                for value in vars(module).values():
                    if isinstance(value, type) and value.__module__ == module.__name__:
                        service = vars(value).get("_declares_service")
                        if service is not None:
                            shipped[service] = module.__name__
        self.assertEqual(SHIPPED_MODULES, shipped)

    def test_service_imports_are_sorted(self):
        others = ["Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot"]
        defs = with_things("Main", others)
        lines = self.generate("Main", defs).splitlines()
        imports = [x for x in lines if x.startswith("import ") and "_service_" in x]
        self.assertEqual(
            [
                "import krpc.services.%s as _service_%s" % (x.lower(), x.lower())
                for x in others
            ],
            imports,
        )

    def test_include_names_a_module(self):
        defs = with_things("Main", ["Other", "Path", "SpaceCenter"])
        includes = {"Other": "other_krpc.other", "Path": "path_krpc/path.py"}
        lines = self.generate("Main", defs, includes).splitlines()
        self.assertIn("import other_krpc.other as _service_other", lines)
        self.assertIn("import path_krpc.path as _service_path", lines)
        # A shipped service with no include takes the module it ships in
        self.assertIn("import krpc.ksp.spacecenter as _service_spacecenter", lines)

    def test_module_runs(self):
        # Importing a stub runs its class bodies, which evaluate the base classes,
        # decorators and default arguments a name the service declares could shadow
        source = self.generate(
            "TestService", self.load_with_deps("TestService", ["KRPC"])
        )
        module = types.ModuleType("testservice")
        exec(compile(source, "testservice", "exec"), module.__dict__)
        self.assertTrue(hasattr(module, "TestService"))

    def test_derived_classes(self):
        # A class follows its base, and leaves the members it inherits to the base
        content = self.generate("ServiceA", class_hierarchy())
        compile(content, "ServiceA.py", "exec")
        self.assertLess(
            content.index("class Shape(_DeclaredObject, metaclass=_DeclaredClass):"),
            content.index("class Circle(Shape):"),
        )
        circle = class_body(content, "Circle")
        self.assertIn("def radius(self)", circle)
        self.assertNotIn("def name(self)", circle)
        self.assertNotIn("def describe(self)", circle)

    def test_base_in_another_service(self):
        content = self.generate("ServiceB", class_hierarchy())
        compile(content, "ServiceB.py", "exec")
        self.assertIn("import krpc.services.servicea as _service_servicea", content)
        self.assertIn("class Ring(_service_servicea.Circle):", content)
        ring = class_body(content, "Ring")
        self.assertIn("def width(self)", ring)
        self.assertNotIn("def name(self)", ring)
        self.assertNotIn("def radius(self)", ring)

    def test_unknown_base(self):
        defs = class_hierarchy()
        service = defs[0]
        service["classes"] = [x for x in service["classes"] if x["name"] != "Shape"]
        with self.assertRaisesRegex(RuntimeError, "ServiceA do not hold"):
            self.generate("ServiceA", defs)

    def test_class_without_members(self):
        defs = class_hierarchy()
        (ring,) = defs[1]["classes"]
        ring["methods"] = [x for x in ring["methods"] if x["name"] != "Width"]
        content = self.generate("ServiceB", defs)
        compile(content, "ServiceB.py", "exec")
        self.assertNotIn("def ", class_body(content, "Ring"))


def with_things(name, others):
    """A service holding a structure Thing, with a field for the structure Thing of each of
    the other services"""
    fields = [fx.field(x, fx.struct_type(x, "Thing")) for x in others]
    defs = [fx.service(name, 1, structs=[fx.struct("Thing", 1, fields)])]
    for i, other in enumerate(others):
        defs.append(fx.service(other, i + 2, structs=[fx.struct("Thing", 1)]))
    return defs


def class_body(content, name):
    """The lines of a class in a generated module, up to the next top-level line"""
    lines = content.split("\n")
    start = next(i for i, x in enumerate(lines) if x.startswith("class %s(" % name))
    end = next(
        (i for i, x in enumerate(lines[start + 1 :], start + 1) if x and x[0] != " "),
        len(lines),
    )
    return "\n".join(lines[start:end])


if __name__ == "__main__":
    unittest.main()
