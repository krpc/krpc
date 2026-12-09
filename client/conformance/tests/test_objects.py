"""Object requirements: object handles and their identity."""

import contextlib

import pytest
import testee_pb2 as pb
from driver import profile, section, values
from driver.errors import assert_argument_error, assert_error_kind, assert_native_error
from driver.framing import encode_object
from driver.helpers import create
from driver.scripted import definitions, is_call, serve_definitions
from driver.testee import TesteeError

import krpc.schema.KRPC_pb2 as KRPC

# Ids for objects the testee makes with the client's constructor
OBJECT_IDS = {
    "zero": 0,
    "small": 1,
    "past-32-bits": 2**32,
    "past-63-bits": 2**63,
    "max": 2**64 - 1,
}


section("Equality")


def test_equality(connected):
    """Two objects with the same id are equal. Objects with different ids are not, and
    an object is not equal to null."""
    alpha = create(connected)
    same = connected.invoke("TestService", "EchoTestObject", values.obj(alpha))
    beta = create(connected, "beta")
    assert alpha.handle != same.handle
    assert connected.compare(alpha, same)
    assert not connected.compare(alpha, beta)
    # The server keeps one object per value of a TestClass
    assert connected.compare(alpha, create(connected))
    assert not connected.compare(alpha, values.null())


def test_hash(connected):
    """Equal objects hash equal, in a language that hashes values."""
    alpha = create(connected)
    same = connected.invoke("TestService", "EchoTestObject", values.obj(alpha))
    assert connected.hash(alpha) == connected.hash(same)


@profile("ordering")
def test_sorting(connected):
    """Objects order by their ids, compared as unsigned integers. An object orders equal
    to itself and to another object with its id. Each of the language's comparison
    operators agrees with this order."""
    alpha = create(connected)
    same = connected.invoke("TestService", "EchoTestObject", values.obj(alpha))
    beta = create(connected, "beta")
    expected = (alpha.id > beta.id) - (alpha.id < beta.id)
    assert expected != 0
    assert connected.order(alpha, beta) == expected
    assert connected.order(beta, alpha) == -expected
    assert connected.order(alpha, alpha) == 0
    assert connected.order(alpha, same) == 0
    small = values.make_object("TestService", "TestClass", OBJECT_IDS["small"])
    large = values.make_object("TestService", "TestClass", OBJECT_IDS["past-63-bits"])
    assert connected.order(small, large) == -1
    assert connected.order(large, small) == 1


section("Object Ids")


def test_get_object_id(connected):
    """The client's object id helper returns the id of an object, and raises the
    argument error for null."""
    alpha = create(connected)
    assert connected.object_id(values.obj(alpha)) == alpha.id
    with pytest.raises(TesteeError) as info:
        connected.object_id(values.null())
    assert_argument_error(connected, info.value.error)


@pytest.mark.parametrize("case", list(OBJECT_IDS))
def test_object_id_range(connected, case):
    """An object holds any ``uint64`` id, including 0, which the server never issues."""
    obj = values.make_object("TestService", "TestClass", OBJECT_IDS[case])
    assert connected.object_id(obj) == OBJECT_IDS[case]


@pytest.mark.parametrize("position", ["target", "argument"])
@pytest.mark.parametrize("object_id", [0, 10**12], ids=["zero", "never-issued"])
def test_unknown_object_id(connected, control, position, object_id):
    """The client sends the id of an object as it is, without checking it. An id the
    server never issued, including 0, raises the error for ``KRPC.ArgumentException``, as the
    target of a call or as an argument."""
    obj = values.make_object("TestService", "TestClass", object_id)
    with pytest.raises(TesteeError) as info:
        if position == "target":
            connected.invoke("TestService", "TestClass_GetValue", obj)
        else:
            connected.invoke("TestService", "NotNullableObject", obj)
    assert_native_error(connected, control, info.value.error, "ArgumentException")


section("Connections")


def two_connections(connected, server, request):
    """Open a second connection, and return the client name of each connection."""
    connected.connect(server, name="second connection", connection="second")
    return {"": request.node.name, "second": "second connection"}


@profile("connections")
def test_method_connection(connected, server, request):
    """A method calls over the connection that returned its object, whichever connection
    runs the call."""
    names = two_connections(connected, server, request)
    for made in names:
        probe = connected.invoke("ConformanceService", "CreateProbe", connection=made)
        for x in names:
            assert (
                connected.invoke(
                    "ConformanceService",
                    "Probe_ClientName",
                    values.obj(probe),
                    connection=x,
                )
                == names[made]
            )


@profile("connections")
def test_static_method_connection(connected, server, request):
    """A static method calls over the connection it is called on. Where classes are values,
    that is the connection of the service the class is reached through. Elsewhere it is the
    connection passed as the method's first argument."""
    names = two_connections(connected, server, request)
    for x, client_name in names.items():
        assert (
            connected.invoke(
                "ConformanceService", "Probe_static_StaticClientName", connection=x
            )
            == client_name
        )


@profile("connections", "bound-classes")
def test_bound_static_method_connection(connected, server, request):
    """A static method called through its class bound to a connection calls over that
    connection."""
    names = two_connections(connected, server, request)
    for x, client_name in names.items():
        assert (
            connected.invoke(
                "ConformanceService",
                "Probe_static_StaticClientName",
                connection=x,
                bound=True,
            )
            == client_name
        )


@profile("connections")
def test_static_method_through_an_object_connection(connected, server, request):
    """In a language that calls a static method on an object, a static method called
    through an object calls over the connection that returned the object."""
    names = two_connections(connected, server, request)
    for made in names:
        probe = connected.invoke("ConformanceService", "CreateProbe", connection=made)
        for x in names:
            assert (
                connected.invoke(
                    "ConformanceService",
                    "Probe_static_StaticClientName",
                    connection=x,
                    through=probe,
                )
                == names[made]
            )


# Each place an object takes in a call
OBJECT_POSITIONS = [
    "argument",
    "method-argument",
    "static-method-argument",
    "property",
    "class-property",
    "list",
    "set",
    "dictionary",
    "tuple",
    "nested",
    "struct",
]


def object_ids(value) -> list[int]:
    """The server ids of the objects in a value, at any depth."""
    if isinstance(value, values.Object):
        return [value.id]
    if isinstance(value, values.Struct):
        value = value.fields
    if isinstance(value, dict):
        value = list(value.values())
    if isinstance(value, (list, tuple, set, frozenset)):
        return [x for item in value for x in object_ids(item)]
    return []


def pass_object(connected, obj, position, connection):
    """Pass an object to a call on a connection, at a position. Returns what the call
    returns, or the value of the property the call sets."""

    def call(procedure, *arguments):
        return connected.invoke(
            "TestService", procedure, *arguments, connection=connection
        )

    def create(value):
        return values.obj(call("CreateTestObject", values.string(value)))

    arg = values.obj(obj)
    beta = values.string("beta")
    if position == "argument":
        return call("EchoTestObject", arg)
    if position == "method-argument":
        return call("TestClass_EchoNullableObject", create("beta"), arg)
    if position == "static-method-argument":
        return call("TestClass_static_StaticNullableObject", arg)
    if position == "property":
        call("set_ObjectProperty", arg)
        return call("get_ObjectProperty")
    if position == "class-property":
        target = create("beta")
        call("TestClass_set_ObjectProperty", target, arg)
        return call("TestClass_get_ObjectProperty", target)
    if position == "list":
        return call("AddToObjectList", values.list_of([arg]), beta)
    if position == "set":
        return call("AddToObjectSet", values.set_of([arg]), beta)
    if position == "dictionary":
        argument = values.dictionary([(values.string("alpha"), arg)])
        return call("AddToObjectDictionary", argument, beta)
    if position == "tuple":
        return call("SwapObjectTuple", values.tuple_of(create("beta"), arg))
    if position == "nested":
        argument = values.list_of([values.list_of([arg])])
        return call("EchoNestedListOfNullableObjects", argument)
    null = values.null()
    argument = values.struct(
        "TestService", "TestNullableStruct", values.sint32(42), null, null, null, arg
    )
    return call("NullableStructEcho", argument)


@profile("connections")
@pytest.mark.parametrize("made", ["default", "second"])
@pytest.mark.parametrize("position", OBJECT_POSITIONS)
def test_object_from_another_connection(connected, server, made, position):
    """An object passes to a call on another connection to the same server: as an
    argument of a procedure, a method or a static method, as the value of a property, and
    inside a collection or a structure. The call gets the object with its id."""
    connected.connect(server, name="second connection", connection="second")
    made, used = ("", "second") if made == "default" else ("second", "")
    alpha = connected.invoke(
        "TestService", "CreateTestObject", values.string("alpha"), connection=made
    )
    assert alpha.id in object_ids(pass_object(connected, alpha, position, used))


def from_both_connections(connected, server):
    """An object from the default connection, and the same object from a second one."""
    connected.connect(server, name="second connection", connection="second")
    alpha = create(connected)
    same = connected.invoke(
        "TestService", "EchoTestObject", values.obj(alpha), connection="second"
    )
    assert alpha.handle != same.handle
    return alpha, same


@profile("connections")
def test_equality_across_connections(connected, server):
    """Objects with the same id are equal, whichever connections returned them."""
    alpha, same = from_both_connections(connected, server)
    assert connected.compare(alpha, same)
    assert connected.compare(same, alpha)


@profile("connections")
def test_hash_across_connections(connected, server):
    """Objects with the same id hash equal, whichever connections returned them, in a
    language that hashes values."""
    alpha, same = from_both_connections(connected, server)
    assert connected.hash(alpha) == connected.hash(same)


section("Closed Connections")


def test_call_after_close(connected):
    """A call through an object after its connection is closed raises the connection
    error."""
    obj = create(connected)
    connected.close()
    with pytest.raises(TesteeError) as info:
        connected.invoke("TestService", "TestClass_GetValue", values.obj(obj))
    assert info.value.error.kind == pb.Error.CONNECTION


section(
    "Inheritance",
    "A class names its base class in the ``base`` field of its definition. The class also "
    "has a procedure for every instance member it inherits, such as ``Circle_get_Name`` for "
    "the ``Name`` property ``Circle`` inherits from ``Shape``. A member added to a base class "
    "from outside its service has a procedure of the base class alone.",
)


def create_circle(connected, name="round"):
    """A new TestService.Circle, derived from TestService.Shape."""
    return connected.invoke(
        "TestService", "CreateCircle", values.string(name), values.double(2)
    )


def test_inherited_member(connected):
    """An instance member a class inherits is a member of the class. Calling it, or the
    procedure of the base class, on an instance acts on that instance."""
    circle = values.obj(create_circle(connected))
    assert connected.invoke("TestService", "Circle_get_Name", circle) == "round"
    connected.invoke("TestService", "Circle_set_Name", circle, values.string("ring"))
    assert connected.invoke("TestService", "Shape_get_Name", circle) == "ring"
    assert connected.invoke("TestService", "Shape_Describe", circle) == ("circle ring")


def test_derived_class_argument(connected):
    """An instance of a class is accepted where its base class is expected."""
    circle = values.obj(create_circle(connected))
    assert connected.invoke("TestService", "DescribeShape", circle) == "circle round"


def test_equality_as_base_class(connected):
    """An object returned as its base class equals the object returned as its own class."""
    circle = create_circle(connected)
    shape = connected.invoke("TestService", "EchoShape", values.obj(circle))
    assert connected.compare(circle, shape)


@profile("inheritance")
def test_object_of_its_own_class(connected):
    """An object returned as its base class is an object of its own class, such as a
    ``Circle`` that ``EchoShape`` returns as a ``Shape``. The members of its own class can be
    called on it."""
    circle = create_circle(connected)
    shape = connected.invoke("TestService", "EchoShape", values.obj(circle))
    assert (shape.service, shape.name) == ("TestService", "Circle")
    assert connected.invoke("TestService", "Circle_get_Radius", values.obj(shape)) == 2


@profile("inheritance", "streams")
def test_streamed_object_of_its_own_class(connected):
    """An object a stream returns as its base class is an object of its own class."""
    circle = create_circle(connected)
    stream = connected.add_stream("TestService", "EchoShape", values.obj(circle))
    shape = stream.get()
    assert (shape.service, shape.name) == ("TestService", "Circle")


def class_ids(server, service_name: str, class_name: str) -> tuple[int, int]:
    """The service id and class id of a class."""
    (service,) = KRPC.Services.FromString(definitions(server, service_name)).services
    (cls,) = [x for x in service.classes if x.name == class_name]
    return service.id, cls.id


@contextlib.contextmanager
def scripted_connection(
    client, server, scripted_server, *service_names, services=None, answer=None
):
    """Connect the client to a scripted server, as serve_definitions does, with the
    definitions of the named services or the given definitions, and close it after"""
    if services is None:
        services = KRPC.Services.FromString(definitions(server, *service_names))
    scripted = serve_definitions(client, scripted_server, services, answer)
    try:
        yield scripted
    finally:
        client.close()


@profile("inheritance")
@pytest.mark.parametrize("ids", ["unset", "unknown service", "unknown class"])
def test_object_of_the_declared_class(client, server, scripted_server, ids):
    """An object with no class ids, or with the ids of a class no service defines, is an
    object of the class it is declared as."""
    service_id, _ = class_ids(server, "TestService", "Circle")
    result = {
        "unset": encode_object(6),
        "unknown service": encode_object(6, 0x7EADBEEF, 1),
        "unknown class": encode_object(6, service_id, 0x7EADBEEF),
    }[ids]

    with scripted_connection(
        client,
        server,
        scripted_server,
        "KRPC",
        "TestService",
        answer=lambda request: KRPC.ProcedureResult(value=result),
    ):
        circle = values.make_object("TestService", "Circle", 5)
        shape = client.invoke("TestService", "EchoShape", circle)
        assert (shape.service, shape.name) == ("TestService", "Shape")


@profile("inheritance")
@pytest.mark.parametrize("relation", ["unrelated", "base"])
def test_object_of_an_unrelated_class(client, server, scripted_server, relation):
    """An object with the ids of a class that does not derive from the class it is declared
    as raises the encoding error, such as an unrelated class or a base of the declared class.
    A server sends no such object."""
    other = "TestClass" if relation == "unrelated" else "Shape"
    result = encode_object(6, *class_ids(server, "TestService", other))

    with scripted_connection(
        client,
        server,
        scripted_server,
        "KRPC",
        "TestService",
        answer=lambda request: KRPC.ProcedureResult(value=result),
    ):
        with pytest.raises(TesteeError) as info:
            if relation == "unrelated":
                circle = values.make_object("TestService", "Circle", 5)
                client.invoke("TestService", "EchoShape", circle)
            else:
                client.invoke(
                    "TestService", "CreateCircle", values.string(""), values.double(1)
                )
        assert_error_kind(client, info.value.error, pb.Error.ENCODING)


# Field 15 of each wire type
UNKNOWN_FIELDS = {
    "varint": b"\x78\x01",
    "fixed64": b"\x79" + bytes(8),
    "length-delimited": b"\x7a\x02ab",
    "fixed32": b"\x7d" + bytes(4),
}


@pytest.mark.parametrize("before", [False, True], ids=["after-id", "before-id"])
@pytest.mark.parametrize("field", list(UNKNOWN_FIELDS))
def test_object_with_an_unknown_field(client, server, scripted_server, field, before):
    """An ``Object`` message with a field the client does not know is decoded without the
    field, as a later server can add one. The field can have any wire type, and come before
    or after the id."""
    unknown = UNKNOWN_FIELDS[field]
    result = unknown + encode_object(6) if before else encode_object(6) + unknown

    with scripted_connection(
        client,
        server,
        scripted_server,
        "KRPC",
        "TestService",
        answer=lambda request: KRPC.ProcedureResult(value=result),
    ):
        circle = values.make_object("TestService", "Circle", 5)
        shape = client.invoke("TestService", "EchoShape", circle)
        assert shape.id == 6


def test_object_argument_is_its_id(client, server, scripted_server):
    """A client sends an object as its id alone, without the class ids the server sent
    with it."""
    circle_ids = class_ids(server, "TestService", "Circle")

    def result(request: KRPC.Request) -> KRPC.ProcedureResult:
        if is_call(request.calls[0], "EchoShape"):
            return KRPC.ProcedureResult(value=encode_object(5, *circle_ids))
        return KRPC.ProcedureResult(value=b"\x00")

    with scripted_connection(
        client, server, scripted_server, "KRPC", "TestService", answer=result
    ) as scripted:
        circle = values.make_object("TestService", "Circle", 5)
        shape = client.invoke("TestService", "EchoShape", circle)
        client.invoke("TestService", "DescribeShape", values.obj(shape))
        (call,) = scripted.wait_for_call("DescribeShape")
        assert call.arguments[0].value == encode_object(5)


def test_base_class_in_another_service(connected):
    """A class derives from a class of another service. An instance of the class has the
    members of its base class, and is accepted where its base class is expected."""
    square = values.obj(
        connected.invoke(
            "ConformanceService",
            "Square_static_Create",
            values.string("box"),
            values.double(1),
        )
    )
    assert connected.invoke("ConformanceService", "Square_get_Name", square) == "box"
    assert connected.invoke("ConformanceService", "Square_get_Side", square) == 1
    assert connected.invoke("TestService", "DescribeShape", square) == "square box"


def create_pentagon(connected, name="star"):
    """A new ConformanceService.Pentagon, derived from ConformanceService.Polygon, which
    derives from TestService.Shape."""
    return connected.invoke(
        "ConformanceService", "Pentagon_static_Create", values.string(name)
    )


def test_member_of_a_base_of_a_base_class(connected):
    """A class inherits the members of every class above it, such as the ``Name`` that
    ``Pentagon`` inherits from ``Shape`` through ``Polygon``."""
    pentagon = values.obj(create_pentagon(connected))
    assert (
        connected.invoke("ConformanceService", "Pentagon_get_Name", pentagon) == "star"
    )
    assert connected.invoke("ConformanceService", "Pentagon_get_Sides", pentagon) == 5
    assert connected.invoke("TestService", "DescribeShape", pentagon) == "pentagon star"


@profile("inheritance")
def test_object_of_its_own_class_below_two_bases(connected):
    """An object returned as a base of its base class is an object of its own class, such
    as a ``Pentagon`` that ``EchoShape`` returns as a ``Shape``."""
    pentagon = create_pentagon(connected)
    shape = connected.invoke("TestService", "EchoShape", values.obj(pentagon))
    assert (shape.service, shape.name) == ("ConformanceService", "Pentagon")
    regular = connected.invoke(
        "ConformanceService", "Pentagon_get_Regular", values.obj(shape)
    )
    assert regular is False


@profile("inheritance")
def test_list_of_objects_of_several_classes(connected):
    """Each object in a list holds its own class, such as a ``Circle``, a ``Triangle`` and a
    ``Pentagon`` in a list of ``Shape``."""
    shapes = [
        create_circle(connected),
        connected.invoke("TestService", "CreateTriangle", values.string("pointy")),
        create_pentagon(connected),
    ]
    result = connected.invoke(
        "TestService", "EchoShapes", values.list_of([values.obj(x) for x in shapes])
    )
    assert [(x.service, x.name) for x in result] == [
        ("TestService", "Circle"),
        ("TestService", "Triangle"),
        ("ConformanceService", "Pentagon"),
    ]


@profile("connections")
def test_derived_class_argument_from_another_connection(connected, server):
    """An object of a derived class from another connection is accepted where its base class
    is expected."""
    connected.connect(server, name="second connection", connection="second")
    circle = connected.invoke(
        "TestService",
        "CreateCircle",
        values.string("round"),
        values.double(2),
        connection="second",
    )
    assert connected.invoke("TestService", "DescribeShape", values.obj(circle)) == (
        "circle round"
    )


@profile("connections")
def test_equality_as_base_class_across_connections(connected, server):
    """An object returned as its base class on another connection equals the object returned
    as its own class."""
    connected.connect(server, name="second connection", connection="second")
    circle = create_circle(connected)
    shape = connected.invoke(
        "TestService", "EchoShape", values.obj(circle), connection="second"
    )
    assert connected.compare(circle, shape)
    assert connected.compare(shape, circle)


@profile("inheritance")
def test_inherited_member_procedure(client, server, scripted_server):
    """A client calls an inherited member through the procedure of the class that declares
    it, such as ``Shape_get_Name`` for the ``Name``
    of a ``Circle``."""

    with scripted_connection(
        client, server, scripted_server, "KRPC", "TestService"
    ) as scripted:
        circle = values.make_object("TestService", "Circle", 1)
        client.invoke("TestService", "Circle_get_Name", circle)
        client.invoke("TestService", "Circle_set_Name", circle, values.string(""))
        client.invoke("TestService", "Circle_Describe", circle)
        scripted.wait_for_call("Shape_get_Name")
        scripted.wait_for_call("Shape_set_Name")
        scripted.wait_for_call("Shape_Describe")


@profile("inheritance")
def test_inherited_member_procedure_of_another_service(client, server, scripted_server):
    """A client calls a member a class inherits from a class of another service through the
    procedure of the class that declares it, such as ``TestService.Shape_get_Name`` for
    the ``Name`` of a ``ConformanceService.Square``."""

    with scripted_connection(
        client, server, scripted_server, "KRPC", "TestService", "ConformanceService"
    ) as scripted:
        square = values.make_object("ConformanceService", "Square", 1)
        client.invoke("ConformanceService", "Square_get_Name", square)
        client.invoke("ConformanceService", "Square_Describe", square)
        scripted.wait_for_call("Shape_get_Name")
        scripted.wait_for_call("Shape_Describe")


@profile("inheritance")
def test_inherited_member_procedure_below_two_bases(client, server, scripted_server):
    """A client calls a member a class inherits from a base of its base class through the
    procedure of the class that declares it, such as ``Shape_get_Name`` for the ``Name``
    of a ``Pentagon``."""

    with scripted_connection(
        client, server, scripted_server, "KRPC", "TestService", "ConformanceService"
    ) as scripted:
        pentagon = values.make_object("ConformanceService", "Pentagon", 1)
        client.invoke("ConformanceService", "Pentagon_get_Name", pentagon)
        client.invoke("ConformanceService", "Pentagon_get_Sides", pentagon)
        scripted.wait_for_call("Shape_get_Name")
        scripted.wait_for_call("Polygon_get_Sides")


@profile("inheritance")
def test_extension_member_of_a_base_class(connected):
    """A member added to a base class from outside its service is a member of each derived
    class. Calling it on an object of a derived class calls the procedure of the base
    class, as the derived class has none."""
    circle = values.obj(create_circle(connected))
    assert connected.invoke("TestService", "Circle_Shout", circle) == "ROUND"


@profile("dynamic")
def test_unknown_base_class(client, server, scripted_server):
    """A client connects to a server whose definitions name a base class that no service
    defines. Each member of the class can be called, through the procedures of the class."""
    services = KRPC.Services.FromString(definitions(server, "KRPC", "TestService"))
    for service in services.services:
        for cls in service.classes:
            if cls.name == "Circle":
                cls.base = "MissingService.Shape"
                cls.base_type.service = "MissingService"

    with scripted_connection(
        client, server, scripted_server, services=services
    ) as scripted:
        circle = values.make_object("TestService", "Circle", 1)
        client.invoke("TestService", "Circle_get_Name", circle)
        client.invoke("TestService", "Circle_set_Name", circle, values.string(""))
        client.invoke("TestService", "Circle_Describe", circle)
        scripted.wait_for_call("Circle_get_Name")
        scripted.wait_for_call("Circle_set_Name")
        scripted.wait_for_call("Circle_Describe")
