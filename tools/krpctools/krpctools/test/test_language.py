import unittest

from ..lang.language import float32_literal, narrow_float32


class TestFloat32Literal(unittest.TestCase):
    def test_literals(self):
        cases = [
            (0.0, "0.0"),
            (1.0, "1.0"),
            (10.0, "10.0"),
            (20.0, "20.0"),
            (100000.0, "100000.0"),
            (-10.0, "-10.0"),
            (0.1, "0.1"),
            (0.5, "0.5"),
            (1e-05, "1e-05"),
            (3.4028234663852886e38, "3.4028235e+38"),
        ]
        for value, text in cases:
            with self.subTest(value=value):
                self.assertEqual(text, float32_literal(narrow_float32(value)))

    def test_value_no_float_holds(self):
        self.assertEqual("16777217.0", float32_literal(16777217))


if __name__ == "__main__":
    unittest.main()
