import unittest

from krpctools.docgen.cnano import CnanoDomain
from krpctools.test.clientgentest import class_hierarchy
from krpctools.test.docgentest import DocGenTestCase


class TestDocGenCnano(DocGenTestCase, unittest.TestCase):
    language = "cnano"
    domain = CnanoDomain

    def test_inherited_members(self):
        # Each member names the class that declares it, through a chain of two bases
        content = self.generate("ServiceB", class_hierarchy())
        entries = content.split(".. function:: ")

        def entry(name):
            return next(x for x in entries if x.split("(")[0].endswith(name))

        self.assertIn(
            "from :func:`krpc_ServiceA_Shape_Describe`", entry("_Ring_Describe")
        )
        self.assertIn("from :func:`krpc_ServiceA_Circle_Radius`", entry("_Ring_Radius"))
        self.assertNotIn("Inherited", entry("_Ring_Width"))


if __name__ == "__main__":
    unittest.main()
