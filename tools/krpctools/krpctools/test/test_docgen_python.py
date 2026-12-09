import unittest

from krpctools.docgen.python import PythonDomain
from krpctools.test.clientgentest import class_hierarchy, without
from krpctools.test.docgentest import DocGenTestCase


class TestDocGenPython(DocGenTestCase, unittest.TestCase):
    language = "python"
    domain = PythonDomain

    def test_inherited_members(self):
        content = self.generate("ServiceB", class_hierarchy())
        self.assertIn(
            "      .. rubric:: Inherited Members\n\n"
            "      * From :class:`ServiceA.Circle`: :meth:`~ServiceA.Circle.radius`\n"
            "      * From :class:`ServiceA.Shape`: "
            ":meth:`~ServiceA.Shape.describe`, :attr:`~ServiceA.Shape.name`\n",
            content,
        )
        self.assertIn(".. method:: width()", content)
        self.assertNotIn(".. method:: radius()", content)
        self.assertNotIn(".. method:: describe()", content)

    def test_derived_classes(self):
        # Each class names the classes derived directly from it, in any service
        content = self.generate("ServiceA", class_hierarchy())
        self.assertIn("   | Derived classes: :class:`Circle`\n", content)
        self.assertIn(
            "   | Base class: :class:`Shape`\n   | Derived classes: :class:`ServiceB.Ring`\n",
            content,
        )

    def test_base_with_no_instance_members(self):
        # Circle declares no member of its own, so Ring lists none from it
        defs = class_hierarchy()
        for service in defs:
            for cls in service["classes"]:
                cls["methods"] = [x for x in cls["methods"] if x["name"] != "Radius"]
        content = self.generate("ServiceB", defs)
        self.assertNotIn("From :class:`ServiceA.Circle`", content)
        self.assertIn("      * From :class:`ServiceA.Shape`: ", content)

    def test_unknown_base_class(self):
        defs = without(class_hierarchy(), "ServiceA")
        content = self.generate("ServiceB", defs)
        self.assertNotIn("Inherited Members", content)
        self.assertNotIn("Base class:", content)
        self.assertIn(".. method:: radius()", content)


if __name__ == "__main__":
    unittest.main()
