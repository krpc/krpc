import unittest

from krpctools.clientgen.java import JavaGenerator
from krpctools.test import fixtures as fx
from krpctools.test.clientgentest import ClientGenTestCase


class TestClientGenJava(ClientGenTestCase, unittest.TestCase):
    language = "java"
    generator = JavaGenerator

    def test_service_named_as_a_nested_class(self):
        with self.assertRaisesRegex(RuntimeError, "cannot be named Classes"):
            self.generate("Classes", [fx.service("Classes", 1)])


if __name__ == "__main__":
    unittest.main()
