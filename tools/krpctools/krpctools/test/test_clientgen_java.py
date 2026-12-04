import unittest

from krpctools.clientgen.java import JavaGenerator
from krpctools.test.clientgentest import ClientGenTestCase


class TestClientGenJava(ClientGenTestCase, unittest.TestCase):
    language = "java"
    generator = JavaGenerator

    def test_service_named_as_a_nested_class(self):
        service = {
            "id": 1,
            "documentation": "",
            "procedures": {},
            "classes": {},
            "enumerations": {},
            "exceptions": {},
            "structs": {},
        }
        with self.assertRaisesRegex(RuntimeError, "cannot be named Classes"):
            self.generate("Classes", {"Classes": service})


if __name__ == "__main__":
    unittest.main()
