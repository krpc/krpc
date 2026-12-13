import unittest

from krpctools.docgen.go import GoDomain
from krpctools.test.docgentest import DocGenTestCase


class TestDocGenGo(DocGenTestCase, unittest.TestCase):
    language = "go"
    domain = GoDomain


if __name__ == "__main__":
    unittest.main()
