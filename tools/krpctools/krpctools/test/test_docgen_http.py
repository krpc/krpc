import unittest

from krpctools.docgen.http import HttpDomain
from krpctools.test.clientgentest import class_hierarchy
from krpctools.test.docgentest import DocGenTestCase


class TestDocGenHttp(DocGenTestCase, unittest.TestCase):
    language = "http"
    domain = HttpDomain
    maxDiff = None

    def test_inherited_members(self):
        # Each member names the class that declares it, through a chain of two bases
        content = self.generate("ServiceB", class_hierarchy())
        entries = content.split(".. http:")

        def entry(path):
            return next(x for x in entries if x.split("\n")[0].endswith(path))

        self.assertIn("from :ref:`ServiceA.Shape <", entry("/ring/(id)/describe"))
        self.assertIn("from :ref:`ServiceA.Circle <", entry("/ring/(id)/radius"))
        self.assertNotIn("Inherited", entry("/ring/(id)/width"))


if __name__ == "__main__":
    unittest.main()
