import unittest
import warnings
from collections import Counter
from typing import Any, NamedTuple
from unittest import mock

import krpc.schema.KRPC_pb2 as KRPC
from krpc.connection import Connection
from krpc.declarations import Lookup, connection_lookup, register, registered
from krpc.error import ServerError
from krpc.service import load_services
from krpc.types import RemoteEnum, Types


class FakeConnection:
    """As much of a client as creating a service needs, without a connection to a server"""

    # Set by create_services
    Generated: Any

    def __init__(self) -> None:
        self._types = Types()

    def _invoke(self, *args: object) -> object:
        raise NotImplementedError

    def _build_call(self, *args: object) -> object:
        raise NotImplementedError


# The classes of a generated module for the service Generated
class Mode(RemoteEnum):
    slow = 0
    fast = 1


class Thing(NamedTuple):
    value: int


class Failure(ServerError):
    pass


register("Generated", Mode, Thing, Failure)


# The connection type of the generated module, which is this module
class GeneratedConnection:
    _declares_service = "Generated"


def generated_service(
    mode_values: dict[str, int], thing_fields: list[str], failure_mapped_type: str = ""
) -> KRPC.Service:
    """The definition of the service Generated, with the given values of its enumeration and
    the given fields of its structure"""
    service = KRPC.Service()
    service.name = "Generated"
    enumeration = service.enumerations.add()
    enumeration.name = "Mode"
    for name, value in mode_values.items():
        enum_value = enumeration.values.add()
        enum_value.name = name
        enum_value.value = value
    struct = service.structs.add()
    struct.name = "Thing"
    for name in thing_fields:
        field = struct.fields.add()
        field.name = name
        field.type.code = KRPC.Type.SINT32
    exception = service.exceptions.add()
    exception.name = "Failure"
    exception.mapped_type = failure_mapped_type
    return service


def add_class(service: KRPC.Service, name: str, base: str = "") -> None:
    """Add a class with a Name property and a Describe method to a service"""
    cls = service.classes.add()
    cls.name = name
    if base:
        base_service, _, base_name = base.partition(".")
        cls.base.code = KRPC.Type.CLASS
        cls.base.service = base_service
        cls.base.name = base_name
    string = KRPC.Type(code=KRPC.Type.STRING)
    prop = cls.properties.add(name="Name", type=string)
    prop.getter.procedure = name + "_get_Name"
    cls.methods.add(name="Describe", procedure=name + "_Describe", return_type=string)


def create_services(
    services: list[KRPC.Service], lookup: Lookup = registered
) -> FakeConnection:
    connection = FakeConnection()
    for service, created in load_services(connection, services, lookup):  # pyright: ignore[reportArgumentType]
        setattr(connection, service.name, created)
    return connection


class CountingDefinition:
    """A service or class definition that counts the reads of its member groups, by the name
    of the definition and the group"""

    GROUPS = ("procedures", "properties", "methods", "static_methods")

    def __init__(self, message: Any, counts: Counter[str], path: str) -> None:
        object.__setattr__(self, "_message", message)
        object.__setattr__(self, "_counts", counts)
        object.__setattr__(self, "_path", path)
        if hasattr(message, "classes"):
            classes = [
                CountingDefinition(x, counts, path + "." + x.name)
                for x in message.classes
            ]
            object.__setattr__(self, "classes", classes)

    def __getattr__(self, name: str) -> Any:
        if name in self.GROUPS:
            self._counts[self._path + "." + name] += 1
        return getattr(self._message, name)

    def __setattr__(self, name: str, value: object) -> None:
        setattr(self._message, name, value)


class TestServiceDefinitions(unittest.TestCase):
    def test_derived_class(self) -> None:
        # The derived class is listed first, and its base is in another service
        derived = KRPC.Service(name="ServiceA")
        add_class(derived, "Circle", "ServiceB.Shape")
        base = KRPC.Service(name="ServiceB")
        add_class(base, "Shape")
        connection = create_services([derived, base])
        circle = connection._types.class_type("ServiceA", "Circle").python_type
        shape = connection._types.class_type("ServiceB", "Shape").python_type
        self.assertTrue(issubclass(circle, shape))
        # The inherited members are those of the base class
        self.assertNotIn("name", vars(circle))
        self.assertNotIn("describe", vars(circle))
        self.assertIs(shape.name, circle.name)
        self.assertIs(shape.describe, circle.describe)

    def test_member_a_deprecated_class_inherits(self) -> None:
        # Shape <- Circle (deprecated) <- Ring, with Ring not deprecated, and
        # Circle <- Oval (deprecated) <- Ellipse, with Ellipse not deprecated
        service = KRPC.Service(name="ServiceA")
        add_class(service, "Shape")
        add_class(service, "Circle", "ServiceA.Shape")
        add_class(service, "Ring", "ServiceA.Circle")
        add_class(service, "Oval", "ServiceA.Circle")
        add_class(service, "Ellipse", "ServiceA.Oval")
        service.classes[1].deprecated = True
        service.classes[1].deprecated_reason = "Use Shape"
        service.classes[3].deprecated = True
        service.classes[3].deprecated_reason = "Use Ellipse"
        for index, cls in enumerate(service.classes):
            cls.id = index + 1
        with mock.patch.object(FakeConnection, "_invoke", return_value="value"):
            connection = create_services([service])

        def warnings_of(name: str) -> list[str]:
            python_type = connection._types.class_type("ServiceA", name).python_type
            obj = python_type(connection, 1)
            with warnings.catch_warnings(record=True) as caught:
                warnings.simplefilter("always")
                obj.describe()
                _ = obj.name
            # A call template names the member through the class, which warns alike
            with warnings.catch_warnings(record=True) as templates:
                warnings.simplefilter("always")
                Connection.get_call_template(python_type.describe)
                Connection.get_call_template(getattr, python_type, "name")
            self.assertEqual(
                [str(x.message) for x in caught], [str(x.message) for x in templates]
            )
            return [str(x.message) for x in caught]

        self.assertEqual(
            [
                "ServiceA.Circle.describe is deprecated: Use Shape",
                "ServiceA.Circle.name is deprecated: Use Shape",
            ],
            warnings_of("Circle"),
        )
        self.assertEqual([], warnings_of("Ring"))
        self.assertEqual([], warnings_of("Shape"))
        self.assertEqual(
            [
                "ServiceA.Oval.describe is deprecated: Use Ellipse",
                "ServiceA.Oval.name is deprecated: Use Ellipse",
            ],
            warnings_of("Oval"),
        )
        self.assertEqual([], warnings_of("Ellipse"))

    def test_call_of_a_deprecated_member_a_deprecated_class_inherits(self) -> None:
        # Shape <- Circle (deprecated), with Shape's Describe deprecated too
        service = KRPC.Service(name="ServiceA")
        add_class(service, "Shape")
        add_class(service, "Circle", "ServiceA.Shape")
        service.classes[1].deprecated = True
        service.classes[1].deprecated_reason = "Use Shape"
        describe = next(x for x in service.classes[0].methods if x.name == "Describe")
        describe.deprecated = True
        describe.deprecated_reason = "Use Name"
        for index, cls in enumerate(service.classes):
            cls.id = index + 1
        with (
            mock.patch.object(FakeConnection, "_invoke", return_value="value"),
            mock.patch.object(FakeConnection, "_build_call", return_value="call"),
        ):
            connection = create_services([service])
            circle = connection._types.class_type("ServiceA", "Circle").python_type
            self.assertEqual("describe", circle.describe.__name__)
            with warnings.catch_warnings(record=True) as caught:
                warnings.simplefilter("always")
                call = Connection.get_call(circle(connection, 1).describe)
        self.assertEqual("call", call._message)
        self.assertEqual(
            ["ServiceA.Circle.describe is deprecated: Use Shape"],
            [str(x.message) for x in caught],
        )

    def test_one_walk_of_each_group_at_connect(self) -> None:
        # Circle (deprecated, so its inherited members are wrapped) derives from Shape, in
        # another service that also has a procedure and a property
        derived = KRPC.Service(name="ServiceA")
        add_class(derived, "Circle", "ServiceB.Shape")
        derived.classes[0].deprecated = True
        derived.classes[0].static_methods.add(
            name="Make", procedure="Circle_static_Make"
        )
        base = KRPC.Service(name="ServiceB")
        add_class(base, "Shape")
        base.procedures.add(name="Run", procedure="Run")
        base.properties.add(name="Size", type=KRPC.Type(code=KRPC.Type.SINT32))
        base.properties[0].getter.procedure = "get_Size"
        counts: Counter[str] = Counter()
        services = [CountingDefinition(x, counts, x.name) for x in (derived, base)]
        create_services(services)  # pyright: ignore[reportArgumentType]
        self.assertEqual(
            {
                "ServiceA.procedures": 1,
                "ServiceA.properties": 1,
                "ServiceA.Circle.methods": 1,
                "ServiceA.Circle.static_methods": 1,
                "ServiceA.Circle.properties": 1,
                "ServiceB.procedures": 1,
                "ServiceB.properties": 1,
                "ServiceB.Shape.methods": 1,
                "ServiceB.Shape.static_methods": 1,
                "ServiceB.Shape.properties": 1,
            },
            dict(counts),
        )

    def test_unknown_base_class(self) -> None:
        service = KRPC.Service(name="ServiceA")
        add_class(service, "Circle", "MissingService.Shape")
        connection = create_services([service])
        circle = connection._types.class_type("ServiceA", "Circle").python_type
        self.assertIn("name", vars(circle))
        self.assertIn("describe", vars(circle))

    def test_matching_definitions_use_the_generated_classes(self) -> None:
        connection = create_services(
            [generated_service({"Slow": 0, "Fast": 1}, ["Value"])]
        )
        self.assertIs(Mode, connection.Generated.Mode)
        self.assertIs(Thing, connection.Generated.Thing)
        self.assertIs(Failure, connection.Generated.Failure)

    def test_differing_definitions_build_their_own_classes(self) -> None:
        connection = create_services(
            [generated_service({"Slow": 0, "Medium": 1, "Fast": 2}, ["Value", "Other"])]
        )
        built_mode = connection.Generated.Mode
        self.assertIsNot(Mode, built_mode)
        self.assertIsNot(Thing, connection.Generated.Thing)
        self.assertEqual(("value", "other"), connection.Generated.Thing._fields)
        # An exception matches on its name and the builtin it derives from
        self.assertIs(Failure, connection.Generated.Failure)

        # A generated value is a value of its own enumeration, and coerces to the built one by
        # its number
        self.assertNotEqual(Mode.fast, built_mode.fast)
        mode_type = connection._types.enumeration_type("Generated", "Mode")
        self.assertIs(
            built_mode.medium, connection._types.coerce_to(Mode.fast, mode_type)
        )

    def test_an_exception_mapped_to_another_builtin_builds_its_own_class(self) -> None:
        connection = create_services(
            [
                generated_service(
                    {"Slow": 0, "Fast": 1}, ["Value"], "System.ArgumentException"
                )
            ]
        )
        self.assertIsNot(Failure, connection.Generated.Failure)
        self.assertTrue(issubclass(connection.Generated.Failure, ValueError))

    def test_an_exception_with_a_narrower_builtin_builds_its_own_class(self) -> None:
        class Narrower(NotImplementedError):
            pass

        Narrower.__name__ = "Failure"
        register("Generated", Narrower)
        try:
            connection = create_services(
                [generated_service({"Slow": 0, "Fast": 1}, ["Value"])]
            )
            self.assertIsNot(Narrower, connection.Generated.Failure)
            self.assertIs(ServerError, connection.Generated.Failure.__base__)
        finally:
            register("Generated", Failure)

    def test_an_enumeration_with_an_alias_uses_the_generated_class(self) -> None:
        class Aliased(RemoteEnum):
            slow = 0
            fast = 1
            quick = 1

        Aliased.__name__ = "Mode"
        register("Generated", Aliased)
        try:
            connection = create_services(
                [generated_service({"Slow": 0, "Fast": 1, "Quick": 1}, ["Value"])]
            )
            self.assertIs(Aliased, connection.Generated.Mode)
        finally:
            register("Generated", Mode)

    def test_an_enumeration_value_enum_reserves_is_escaped(self) -> None:
        connection = create_services(
            [generated_service({"Mro": 0, "Fast": 1}, ["Value"])]
        )
        self.assertEqual(0, connection.Generated.Mode.mro_.value)

    def test_a_number_the_server_lacks_does_not_coerce(self) -> None:
        connection = create_services([generated_service({"Slow": 0}, ["Value"])])
        mode_type = connection._types.enumeration_type("Generated", "Mode")
        self.assertIs(
            connection.Generated.Mode.slow,
            connection._types.coerce_to(Mode.slow, mode_type),
        )
        self.assertRaises(ValueError, connection._types.coerce_to, Mode.fast, mode_type)

    def test_a_later_registration_replaces_an_earlier_one(self) -> None:
        class Newer(RemoteEnum):
            slow = 0
            fast = 1

        Newer.__name__ = "Mode"
        register("Generated", Newer)
        try:
            connection = create_services(
                [generated_service({"Slow": 0, "Fast": 1}, ["Value"])]
            )
            self.assertIs(Newer, connection.Generated.Mode)
            # A connection type with the service takes the classes of its own module
            connection = create_services(
                [generated_service({"Slow": 0, "Fast": 1}, ["Value"])],
                connection_lookup(GeneratedConnection),
            )
            self.assertIs(Mode, connection.Generated.Mode)
        finally:
            register("Generated", Mode)

    def test_a_connection_type_module_lacking_a_class_builds_it(self) -> None:
        class Other(RemoteEnum):
            first = 0

        register("Generated", Other)
        service = generated_service({"Slow": 0, "Fast": 1}, ["Value"])
        enumeration = service.enumerations.add()
        enumeration.name = "Other"
        enumeration.values.add(name="First", value=0)
        # The registry has Other, but the connection type's module does not
        connection = create_services([service], connection_lookup(GeneratedConnection))
        self.assertIsNot(Other, connection.Generated.Other)
        self.assertIs(Mode, connection.Generated.Mode)

    def test_a_connection_type_module_outside_sys_modules_uses_the_registry(
        self,
    ) -> None:
        class Unlisted:
            _declares_service = "Generated"

        Unlisted.__module__ = "not_in_sys_modules"
        connection = create_services(
            [generated_service({"Slow": 0, "Fast": 1}, ["Value"])],
            connection_lookup(Unlisted),
        )
        self.assertIs(Mode, connection.Generated.Mode)


if __name__ == "__main__":
    unittest.main()
