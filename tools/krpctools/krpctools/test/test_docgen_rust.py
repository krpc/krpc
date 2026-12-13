import unittest

from krpctools.docgen.rust import RustDomain
from krpctools.test import fixtures as fx
from krpctools.test.docgentest import DocGenTestCase


class TestDocGenRust(DocGenTestCase, unittest.TestCase):
    language = "rust"
    domain = RustDomain

    def test_member_with_no_rust_form(self):
        # The stubs leave out a member whose type the client has no form for, a set of
        # floating point values here, and so do the pages
        doc = "<doc>\n<summary>\nA procedure.\n</summary>\n</doc>"
        doubles = fx.typ("set", types=[fx.typ("double")])
        procedures = [
            fx.procedure("Kept", 1, documentation=doc),
            fx.procedure("Left", 2, [fx.parameter("x", doubles)], documentation=doc),
        ]
        defs = [fx.service("S", 1, procedures=procedures)]
        content = self.generate("S", defs)
        self.assertIn("kept(", content)
        self.assertNotIn("left(", content)


if __name__ == "__main__":
    unittest.main()
