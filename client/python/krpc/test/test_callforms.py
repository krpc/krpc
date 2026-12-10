import unittest
import warnings
from unittest import mock

from krpc.call import Call
from krpc.test.servertestcase import ServerTestCase

# A module global, as a lambda in a test can read one
VALUE = 2.5


class TestCallForms(ServerTestCase, unittest.TestCase):
    def setUp(self) -> None:
        self.service = self.conn.test_service
        self.obj = self.service.create_test_object("jeb")

    def assertSameCall(self, first: Call, second: Call) -> None:
        self.assertEqual(first._message, second._message)

    def test_lambda_of_a_service_property(self) -> None:
        service = self.service
        self.assertSameCall(
            self.conn.get_call(getattr, service, "string_property"),
            self.conn.get_call(lambda: service.string_property),
        )

    def test_lambda_of_an_object_property(self) -> None:
        obj = self.obj
        self.assertSameCall(
            self.conn.get_call(getattr, obj, "int_property"),
            self.conn.get_call(lambda: obj.int_property),
        )

    def test_lambda_of_a_service_of_a_captured_connection(self) -> None:
        conn = self.conn
        self.assertSameCall(
            self.conn.get_call(getattr, conn.test_service, "string_property"),
            self.conn.get_call(lambda: conn.test_service.string_property),
        )

    def test_lambda_of_a_method(self) -> None:
        service = self.service
        obj = self.obj
        y = 1
        self.assertSameCall(
            self.conn.get_call(service.add_multiple_values, VALUE, 1, -2),
            self.conn.get_call(lambda: service.add_multiple_values(VALUE, y, -2)),
        )
        self.assertSameCall(
            self.conn.get_call(obj.float_to_string, 3.5),
            self.conn.get_call(lambda: obj.float_to_string(x=3.5)),
        )

    def test_lambda_of_a_method_given_a_value_the_client_holds(self) -> None:
        service = self.service
        self.assertSameCall(
            self.conn.get_call(service.enum_echo, service.TestEnum.value_b),
            self.conn.get_call(lambda: service.enum_echo(service.TestEnum.value_b)),
        )

    def test_def_of_one_assignment_is_a_setter(self) -> None:
        obj = self.obj

        def set_int(value: int) -> None:
            obj.int_property = value

        self.assertSameCall(
            self.conn.get_call(setattr, obj, "int_property", 7),
            self.conn.get_call(set_int, 7),
        )

    def test_def_assigning_a_constant(self) -> None:
        obj = self.obj

        def set_int() -> None:
            """Sets the property to a constant"""
            obj.int_property = 7

        self.assertSameCall(
            self.conn.get_call(setattr, obj, "int_property", 7),
            self.conn.get_call(set_int),
        )

    def test_a_setter_takes_its_one_value(self) -> None:
        obj = self.obj

        def set_int(value: int) -> None:
            obj.int_property = value

        with self.assertRaises(TypeError):
            self.conn.get_call(set_int)
        with self.assertRaises(TypeError):
            self.conn.get_call(set_int, 1, 2)
        with self.assertRaises(TypeError):
            self.conn.get_call(lambda: obj.int_property, 1)

    def test_more_than_one_call_is_not_a_call(self) -> None:
        service = self.service
        obj = self.obj

        def set_twice(value: int) -> None:
            obj.int_property = value
            obj.int_property = value

        def set_constant(_value: int) -> None:
            obj.int_property = 1

        for func in (
            lambda: service.create_test_object("x").int_property,
            lambda: service.float_to_string(obj.int_property),
            lambda: obj.int_property + 1,
            lambda: obj.object_property.int_property,  # pyright: ignore[reportOptionalMemberAccess]
            lambda: obj.float_to_string,
            set_twice,
            set_constant,
        ):
            with self.assertRaisesRegex(ValueError, "one remote call"):
                self.conn.get_call(func)

    def test_a_stream_of_a_lambda_is_a_stream_of_the_call(self) -> None:
        service = self.service
        service.string_property = "foo"
        with mock.patch.object(
            self.conn._internal, "add_function_stream", side_effect=AssertionError
        ):
            with self.conn.add_stream(lambda: service.string_property) as stream:
                self.assertEqual("foo", stream())

    def test_a_stream_of_a_setter_def(self) -> None:
        obj = self.obj

        def set_int(value: int) -> None:
            obj.int_property = value

        with self.conn.add_stream(set_int, 42) as stream:
            self.assertIsNone(stream())
        self.assertEqual(42, obj.int_property)

    def test_a_value_for_a_function_that_is_not_one_call(self) -> None:
        obj = self.obj
        with self.assertRaisesRegex(ValueError, "one assignment"):
            self.conn.add_stream(lambda: obj.int_property + 1, 1)

    def test_a_call_is_not_its_message(self) -> None:
        call = self.conn.get_call(getattr, self.service, "string_property")
        with self.assertRaisesRegex(TypeError, "Procedure"):
            self.conn.krpc.Expression.call(call._message)

    def test_a_lambda_of_a_deprecated_property_warns(self) -> None:
        service = self.service
        with warnings.catch_warnings(record=True) as caught:
            warnings.simplefilter("always")
            self.conn.get_call(lambda: service.deprecated_property)
        self.assertTrue(any(issubclass(w.category, DeprecationWarning) for w in caught))


if __name__ == "__main__":
    unittest.main()
