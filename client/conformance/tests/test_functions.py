"""Server side function requirements.

Functions are built through the client's KRPC.Expression and KRPC.Type stubs. A function that
calls ConformanceService.Value lets a test choose when its value changes or fails.
"""

import math

import pytest
import testee_pb2 as pb
from driver import profile, section, values
from driver.errors import (
    assert_argument_error,
    assert_error_kind,
    assert_server_error_kind,
    is_removed_error,
)
from driver.framing import encode_object
from driver.functions import Functions
from driver.helpers import ended, name, raised
from driver.scripted import functions_script, is_call, null_stream_ids
from driver.testee import REPLY_TIMEOUT, TesteeError, wait_until

import krpc.schema.KRPC_pb2 as KRPC


@pytest.fixture
def functions(connected):
    return Functions(connected)


# The cases of a function value type
VALUE_TYPES = [
    "double",
    "nullable sint32",
    "list(sint32)",
    "empty list(sint32)",
    "list(nullable sint32)",
    "TestClass",
    "list(nullable TestClass)",
    "dictionary(string,nullable TestClass)",
    "tuple(sint32,nullable TestClass)",
    "TestStruct",
]

# The extremes of each integer type
SINT32 = (-(2**31), 2**31 - 1)
SINT64 = (-(2**63), 2**63 - 1)

# Values of each type, by case, with their type. The object is made by the test.
TYPES = {
    "double": ("double", values.double(1.5)),
    "double-nan": ("double", values.double(math.nan)),
    "double-infinity": ("double", values.double(math.inf)),
    "double-negative-infinity": ("double", values.double(-math.inf)),
    "float": ("float", values.float32(1.5)),
    "float-nan": ("float", values.float32(math.nan)),
    "float-infinity": ("float", values.float32(math.inf)),
    "float-negative-infinity": ("float", values.float32(-math.inf)),
    "sint32-min": ("sint32", values.sint32(SINT32[0])),
    "sint32-max": ("sint32", values.sint32(SINT32[1])),
    "sint64-min": ("sint64", values.sint64(SINT64[0])),
    "sint64-max": ("sint64", values.sint64(SINT64[1])),
    "uint32-max": ("uint32", values.uint32(2**32 - 1)),
    "uint64-max": ("uint64", values.uint64(2**64 - 1)),
    "bool": ("bool", values.boolean(True)),
    "string": ("string", values.string("foo")),
    "bytes": ("bytes", values.data(b"\x00\xff")),
    "object": ("TestClass", None),
    "enum": ("TestEnum", values.enum("TestService", "TestEnum", 1)),
    "struct": (
        "TestStruct",
        values.struct(
            "TestService",
            "TestStruct",
            values.sint32(1),
            values.string("foo"),
            values.enum("TestService", "TestEnum", 2),
            values.list_of([values.sint32(3)]),
        ),
    ),
    "tuple": (
        "tuple(sint32,bool)",
        values.tuple_of(values.sint32(1), values.boolean(True)),
    ),
    "list": ("list(sint32)", values.list_of([values.sint32(1), values.sint32(2)])),
    "set": ("set(sint32)", values.set_of([values.sint32(1), values.sint32(2)])),
    "nested-dictionary": (
        "dictionary(string,list(sint32))",
        values.dictionary([(values.string("a"), values.list_of([values.sint32(1)]))]),
    ),
    "null": ("nullable sint32", values.null()),
}

# The parameter type and the arguments of a run, for each wrong set of arguments
ARGUMENT_ERRORS = {
    "too-few": ("sint32", []),
    "too-many": (
        "sint32",
        [("sint32", values.sint32(1)), ("sint32", values.sint32(2))],
    ),
    "wrong-type": ("sint32", [("string", values.string("foo"))]),
    "null": ("sint32", [("nullable sint32", values.null())]),
    "list-item-type": (
        "list(sint32)",
        [("list(string)", values.list_of([values.string("foo")]))],
    ),
    "null-list-item": (
        "list(sint32)",
        [("list(nullable sint32)", values.list_of([values.sint32(1), values.null()]))],
    ),
    "short-tuple": (
        "tuple(sint32,bool)",
        [("tuple(sint32)", values.tuple_of(values.sint32(1)))],
    ),
    "out-of-range": ("sint32", [("sint64", values.sint64(2**31))]),
    "out-of-range-list-item": (
        "list(sint32)",
        [("list(sint64)", values.list_of([values.sint64(1), values.sint64(2**31)]))],
    ),
}

# The KRPC.Type static method for each scalar type
SCALAR_TYPES = {
    "double": "Double",
    "float": "Float",
    "sint32": "Int",
    "sint64": "Long",
    "uint32": "UInt",
    "uint64": "ULong",
    "bool": "Bool",
    "string": "String",
    "bytes": "Bytes",
}

# The KRPC.Type static method for each TestService type
SERVICE_TYPES = {
    "TestClass": "ClassType",
    "TestEnum": "EnumerationType",
    "TestFlags": "EnumerationType",
    "TestStruct": "StructType",
}


def split_types(names):
    """The type names in a comma separated list, splitting only at the top level."""
    result, depth, start = [], 0, 0
    for i, c in enumerate(names):
        depth += {"(": 1, ")": -1}.get(c, 0)
        if c == "," and depth == 0:
            result.append(names[start:i])
            start = i + 1
    return [*result, names[start:]]


def krpc_type(functions, typ):
    """The KRPC.Type for a type the driver names."""
    if typ in SCALAR_TYPES:
        return functions.type(SCALAR_TYPES[typ])
    if typ in SERVICE_TYPES:
        return functions.type(
            SERVICE_TYPES[typ], values.string("TestService"), values.string(typ)
        )
    if typ.startswith("nullable "):
        return functions.type(
            "NullableType", krpc_type(functions, typ.removeprefix("nullable "))
        )
    kind, items = typ[:-1].split("(", 1)
    items = [krpc_type(functions, x) for x in split_types(items)]
    if kind == "tuple":
        return functions.type("TupleType", values.list_of(values.obj(x) for x in items))
    method = {"list": "ListType", "set": "SetType", "dictionary": "DictionaryType"}
    return functions.type(method[kind], *items)


def typed_function(connected, functions, case):
    """A function of a value type, its type and its value."""
    if case == "double":
        return functions.expression("ConstantDouble", values.double(2.5)), case, 2.5
    if case == "nullable sint32":
        nullable = krpc_type(functions, case)
        return functions.expression("ConstantNull", nullable), case, None
    if case == "list(sint32)":
        items = [functions.expression("ConstantInt", values.sint32(x)) for x in (1, 2)]
        function = functions.expression(
            "CreateList", values.list_of(values.obj(x) for x in items)
        )
        return function, case, [1, 2]
    if case == "empty list(sint32)":
        function = connected.call_function(
            "TestService", "EchoNullableList", values.list_of([])
        )
        return function, "list(sint32)", []
    if case == "list(nullable sint32)":
        function = connected.call_function(
            "TestService",
            "EchoListOfNullableInts",
            values.list_of([values.sint32(5), values.null()]),
        )
        return function, case, [5, None]
    if case == "list(nullable TestClass)":
        alpha = connected.invoke(
            "TestService", "CreateTestObject", values.string("alpha")
        )
        function = connected.call_function(
            "TestService",
            "EchoListOfNullableObjects",
            values.list_of([values.obj(alpha), values.null()]),
        )
        return function, case, ["value=alpha", None]
    if case == "dictionary(string,nullable TestClass)":
        alpha = connected.invoke(
            "TestService", "CreateTestObject", values.string("alpha")
        )
        function = connected.call_function(
            "TestService",
            "EchoDictionaryOfNullableObjects",
            values.dictionary(
                [
                    (values.string("a"), values.obj(alpha)),
                    (values.string("b"), values.null()),
                ]
            ),
        )
        return function, case, {"a": "value=alpha", "b": None}
    if case == "tuple(sint32,nullable TestClass)":
        function = connected.call_function(
            "TestService",
            "EchoTupleWithANullableObject",
            values.tuple_of(values.sint32(1), values.null()),
        )
        return function, case, (1, None)
    if case == "TestStruct":
        struct = TYPES["struct"][1]
        function = connected.call_function("TestService", "StructEcho", struct)
        return function, case, values.native(struct)
    assert case == "TestClass", case
    function = connected.call_function(
        "TestService", "CreateTestObject", values.string("alpha")
    )
    return function, case, "value=alpha"


# The cases of a type that does not describe a function's value
MISMATCHES = [
    "string-for-sint32",
    "list-for-sint32",
    "short-tuple",
    "list-for-set",
    "dictionary-value-type",
    "sint32-for-enum",
    "list-for-list-of-nullable",
]


def mismatched_function(connected, functions, case):
    """A function, and a type that does not describe its value."""
    one = functions.expression("ConstantInt", values.sint32(1))
    if case == "string-for-sint32":
        return one, "string"
    if case == "list-for-sint32":
        return one, "list(sint32)"
    if case == "short-tuple":
        true = functions.expression("ConstantBool", values.boolean(True))
        items = values.list_of([values.obj(one), values.obj(true)])
        return functions.expression("CreateTuple", items), "tuple(sint32)"
    if case == "list-for-set":
        return (
            functions.expression("CreateSet", values.set_of([values.obj(one)])),
            "list(sint32)",
        )
    if case == "dictionary-value-type":
        key = functions.expression("ConstantString", values.string("a"))
        function = functions.expression(
            "CreateDictionary",
            values.list_of([values.obj(key)]),
            values.list_of([values.obj(one)]),
        )
        return function, "dictionary(string,list(sint32))"
    if case == "sint32-for-enum":
        function = functions.expression(
            "ConstantEnum",
            values.string("TestService"),
            values.string("TestEnum"),
            values.sint32(1),
        )
        return function, "sint32"
    assert case == "list-for-list-of-nullable", case
    function = connected.call_function(
        "TestService",
        "EchoListOfNullableInts",
        values.list_of([values.sint32(5), values.null()]),
    )
    return function, "list(sint32)"


# The types that a null value can be read at, in a language whose type cannot hold null
NOT_NULLABLE = ["double", "TestClass"]


def null_function(connected, request, typ):
    """A function whose value is null, of the given type, and a function that sets the
    value and returns it, as typed_value gives it."""
    if typ == "double":
        function = connected.call_function(
            "ConformanceService", "Double", values.string(name(request))
        )

        def set_double():
            connected.invoke(
                "ConformanceService",
                "SetDouble",
                values.string(name(request)),
                values.double(1.5),
            )
            return 1.5

        return function, set_double
    assert typ == "TestClass", typ
    obj = connected.invoke("TestService", "CreateTestObject", values.string("alpha"))
    function = connected.call_function(
        "TestService", "TestClass_get_ObjectProperty", values.obj(obj)
    )

    def set_object():
        connected.invoke(
            "TestService",
            "TestClass_set_ObjectProperty",
            values.obj(obj),
            values.obj(obj),
        )
        return "value=alpha"

    return function, set_object


def typed_value(connected, typ, value):
    """A function's value, with an object read through a call."""
    if value is None:
        return None
    if typ == "TestClass":
        return connected.invoke("TestService", "TestClass_GetValue", values.obj(value))
    if typ == "list(nullable TestClass)":
        return [
            None if x is None else typed_value(connected, "TestClass", x) for x in value
        ]
    if typ == "dictionary(string,nullable TestClass)":
        return {k: typed_value(connected, "TestClass", x) for k, x in value.items()}
    return value


section("Streams")


@profile("functions", "streams")
def test_stream(connected, functions, control, request):
    """A stream of a function delivers the function's value as it changes."""
    two = functions.expression("ConstantInt", values.sint32(2))
    double = functions.expression("Multiply", functions.value(name(request)), two)
    stream = connected.add_function_stream(double, "sint32")
    assert stream.get() == 0
    control.conformance_service.set_value(name(request), 21)
    assert wait_until(lambda: stream.get() == 42)


@profile("functions", "streams")
def test_stream_error(connected, functions, control, request):
    """An error from a function ends its stream with that error, and leaves other
    streams running."""
    failing = connected.add_function_stream(
        functions.value(name(request, "failing")), "sint32"
    )
    other = connected.add_function_stream(
        functions.value(name(request, "other")), "sint32"
    )
    assert failing.get() == 0
    assert other.get() == 0
    control.conformance_service.fail_value(
        name(request, "failing"), "Failed by the test"
    )
    assert wait_until(lambda: ended(failing))
    error = raised(failing.get)
    assert error.kind == pb.Error.SERVER
    assert "Failed by the test" in error.message
    control.conformance_service.set_value(name(request, "other"), 1)
    assert wait_until(lambda: other.get() == 1)


@profile("functions", "streams")
def test_two_streams_of_one_function(connected, functions, control, request):
    """Each stream added for one function is a separate stream. Removing one leaves the
    other, and reading the removed one raises the stream error."""
    function = functions.value(name(request))
    first = connected.add_function_stream(function, "sint32")
    second = connected.add_function_stream(function, "sint32")
    assert first.get() == 0
    assert second.get() == 0
    first.remove()
    control.conformance_service.set_value(name(request), 1)
    assert wait_until(lambda: second.get() == 1)
    assert is_removed_error(connected, raised(first.get))


@profile("functions", "streams")
def test_stream_without_a_value(connected, control, request):
    """A stream of a function with no value runs the function on each update, for its
    effects. Its value is the client's null value. An error from the function ends the
    stream with that error."""
    function = connected.call_function(
        "ConformanceService", "Increment", values.string(name(request))
    )
    stream = connected.add_function_stream(function, "")
    assert stream.get() is None
    assert wait_until(lambda: control.conformance_service.value(name(request)) >= 3)
    control.conformance_service.fail_value(name(request), "Failed by the test")
    assert wait_until(lambda: ended(stream))
    assert "Failed by the test" in raised(stream.get).message


@profile("functions", "streams")
def test_stream_of_a_function_that_waits(connected):
    """A stream of a function that calls an operation delivers the function's value once
    each run of the function ends."""
    function = connected.call_function(
        "ConformanceService", "ValueAfter", values.sint32(3)
    )
    stream = connected.add_function_stream(function, "sint32")
    assert stream.get() == 3


section("Events")


@profile("functions", "streams")
def test_null_stream_id(client, server, scripted_server):
    """A null result for the call that adds a stream of a function raises the encoding
    error. The next call succeeds."""
    null_stream_ids(client, server, scripted_server)
    try:
        function = Functions(client).expression("ConstantInt", values.sint32(2))
        with pytest.raises(TesteeError) as info:
            client.add_function_stream(function, "sint32")
        assert_error_kind(client, info.value.error, pb.Error.ENCODING)
        assert client.invoke("TestService", "Int32ToString", values.sint32(1)) == ""
    finally:
        client.close()


@profile("events", "functions")
def test_null_event(client, server, scripted_server):
    """A null result for the call that adds an event over a function raises the encoding
    error. The next call succeeds."""
    null_stream_ids(client, server, scripted_server)
    try:
        function = Functions(client).expression("ConstantBool", values.boolean(True))
        with pytest.raises(TesteeError) as info:
            client.add_function_event(function)
        assert_error_kind(client, info.value.error, pb.Error.ENCODING)
        assert client.invoke("TestService", "Int32ToString", values.sint32(1)) == ""
    finally:
        client.close()


@profile("events", "functions")
def test_add_event(connected, functions, control, request):
    """An event added with ``KRPC.AddEvent``, over a server side function, fires."""
    one = functions.expression("ConstantInt", values.sint32(1))
    value = functions.value(name(request))
    event = connected.add_function_event(functions.expression("Equal", value, one))
    control.conformance_service.set_value(name(request), 1)
    assert event.wait(REPLY_TIMEOUT)


@profile("events", "functions")
def test_event_of_a_function_that_waits(connected, functions):
    """An event over a function that calls an operation fires once a run of the function
    ends true."""
    after = connected.call_function(
        "ConformanceService", "ValueAfter", values.sint32(2)
    )
    two = functions.expression("ConstantInt", values.sint32(2))
    event = connected.add_function_event(functions.expression("Equal", after, two))
    assert event.wait(REPLY_TIMEOUT)


@profile("events", "functions")
def test_two_events_of_one_function(connected, functions, control, request):
    """Each event added for one function is a separate event. Removing one leaves the
    other."""
    one = functions.expression("ConstantInt", values.sint32(1))
    function = functions.expression("Equal", functions.value(name(request)), one)
    first = connected.add_function_event(function)
    second = connected.add_function_event(function)
    first.remove()
    control.conformance_service.set_value(name(request), 1)
    assert second.wait(REPLY_TIMEOUT)


section("Running")


@profile("functions")
def test_compile(client, server, scripted_server):
    """Compiling a function built with the expression API calls ``KRPC.CompileFunction`` with
    it."""
    scripted = functions_script(client, server, scripted_server)
    try:
        function = Functions(client).expression("ConstantInt", values.sint32(2))
        client.compile_function(function)
        (call,) = scripted.wait_for_call("CompileFunction")
        # The scripted server gives each function the object id 1
        assert call.arguments[0].value == encode_object(1)
    finally:
        client.close()


@profile("functions")
def test_run(connected, functions):
    """Running a function passes the arguments to its parameters in order, and returns
    its value."""
    x = functions.parameter("x", functions.type("Int"))
    n = functions.parameter("n", functions.type("Int"))
    function = functions.lambda_([x, n], functions.expression("Subtract", x, n))
    result = connected.run_function(
        function, "sint32", ("sint32", values.sint32(6)), ("sint32", values.sint32(2))
    )
    assert result == 4
    result = connected.run_function(
        function, "sint32", ("sint32", values.sint32(1)), ("sint32", values.sint32(-4))
    )
    assert result == 5


@profile("functions")
@pytest.mark.parametrize("case", list(TYPES))
def test_argument_types(connected, functions, case):
    """A run passes an argument of each type to its parameter, and decodes a value of
    each type. ``NaN``, the infinities, the extremes of each integer type and a null
    arrive intact."""
    typ, argument = TYPES[case]
    if case == "object":
        alpha = connected.invoke(
            "TestService", "CreateTestObject", values.string("alpha")
        )
        argument = values.obj(alpha)
    x = functions.parameter("x", krpc_type(functions, typ))
    result = connected.run_function(functions.lambda_([x], x), typ, (typ, argument))
    if case.endswith("-nan"):
        assert math.isnan(result), result
    elif case == "object":
        assert typed_value(connected, typ, result) == "value=alpha"
    else:
        assert result == values.native(argument), result


@profile("functions")
def test_run_a_call(connected):
    """The client builds a function that makes a call with ``KRPC.Expression.Call``, from
    the same call it builds for a stream of the procedure. Running the function returns the
    call's result."""
    function = connected.call_function(
        "TestService", "Int32ToString", values.sint32(42)
    )
    assert connected.run_function(function, "string") == "42"


@profile("functions")
def test_run_a_function_that_waits(connected):
    """A function that calls an operation waits for it to complete, over as many updates
    as the operation takes. The run returns once the function ends."""
    function = connected.call_function(
        "ConformanceService", "ValueAfter", values.sint32(3)
    )
    assert connected.run_function(function, "sint32") == 3


@profile("functions")
@pytest.mark.parametrize(
    "case", ["procedure", "property", "method", "class-property", "static-method"]
)
def test_call_member_kinds(connected, case):
    """The client builds the call for a stream of each kind of member: a procedure, a
    property, a class method, a class property and a static method. A function that makes
    the call with ``KRPC.Expression.Call`` returns the member's value."""
    obj = connected.invoke("TestService", "CreateTestObject", values.string("alpha"))
    if case == "procedure":
        call = ("Int32ToString", values.sint32(42))
        typ, expected = "string", "42"
    elif case == "property":
        connected.invoke("TestService", "set_StringProperty", values.string("foo"))
        call = ("get_StringProperty",)
        typ, expected = "string", "foo"
    elif case == "method":
        call = ("TestClass_GetValue", values.obj(obj))
        typ, expected = "string", "value=alpha"
    elif case == "class-property":
        connected.invoke(
            "TestService",
            "TestClass_set_IntProperty",
            values.obj(obj),
            values.sint32(7),
        )
        call = ("TestClass_get_IntProperty", values.obj(obj))
        typ, expected = "sint32", 7
    else:
        call = (
            "TestClass_static_StaticMethod",
            values.string("beta"),
            values.string("gamma"),
        )
        typ, expected = "string", "staticbetagamma"
    function = connected.call_function("TestService", *call)
    assert connected.run_function(function, typ) == expected


@profile("functions", "bound-classes")
def test_call_bound_static_method(connected):
    """The client builds the call for a static method called through its class bound to
    the connection. A function that makes the call returns the method's value."""
    function = connected.call_function(
        "TestService",
        "TestClass_static_StaticMethod",
        values.string("beta"),
        values.string("gamma"),
        bound=True,
    )
    assert connected.run_function(function, "string") == "staticbetagamma"


@profile("functions")
def test_call_with_a_call_argument(connected):
    """A function the client builds over one call computes an argument of another call. Here
    the instance of a class method is computed by a call that creates the object."""
    create = connected.call_function(
        "TestService", "CreateTestObject", values.string("beta")
    )
    function = connected.call_with_arguments(
        "TestService", "TestClass_GetValue", [], {0: create}, template=True
    )
    assert connected.run_function(function, "string") == "value=beta"


@profile("functions")
def test_run_without_a_value(connected, control, request):
    """Running a function with no value runs it once, for its effects, and returns the
    client's null value."""
    function = connected.call_function(
        "ConformanceService", "Increment", values.string(name(request))
    )
    assert connected.run_function(function, "") is None
    assert control.conformance_service.value(name(request)) == 1


@profile("functions")
def test_run_error(connected, functions, control, request):
    """An error from a function raises that error from the run."""
    control.conformance_service.fail_value(name(request), "Failed by the test")
    error = raised(
        lambda: connected.run_function(functions.value(name(request)), "sint32")
    )
    assert error.kind == pb.Error.SERVER, error
    assert "Failed by the test" in error.message


@profile("functions")
@pytest.mark.parametrize("case", list(ARGUMENT_ERRORS))
def test_run_argument_errors(connected, functions, case):
    """A wrong number of arguments, an argument of the wrong type, a number out of the range
    of the parameter's type, or a null for a parameter that cannot hold null, raises the
    argument error. This includes a collection whose items do not match the
    parameter's type. The error can be the server's ``KRPC.ArgumentException``, for a client
    that maps it to its argument error."""
    typ, args = ARGUMENT_ERRORS[case]
    x = functions.parameter("x", krpc_type(functions, typ))
    function = functions.lambda_([x], x)
    error = raised(lambda: connected.run_function(function, typ, *args))
    assert_argument_error(connected, error)


@profile("functions", "streams")
def test_stream_with_parameters(connected, functions):
    """Adding a stream for a function with parameters raises the client's argument error."""
    flag = functions.parameter("b", functions.type("Bool"))
    function = functions.lambda_([flag], flag)
    assert_argument_error(
        connected, raised(lambda: connected.add_function_stream(function, "bool"))
    )


@profile("events", "functions")
def test_event_with_parameters(connected, functions):
    """Adding an event for a function with parameters raises the client's argument error."""
    flag = functions.parameter("b", functions.type("Bool"))
    function = functions.lambda_([flag], flag)
    assert_argument_error(
        connected, raised(lambda: connected.add_function_event(function))
    )


section(
    "Call Templates",
    "A call template names a procedure through its class or service, with no instance. "
    "It carries no arguments, so that ``KRPC.Expression.CallWithArguments`` supplies each one.",
)


def template_object(connected, functions):
    """An object, and a function whose value is the object."""
    obj = connected.invoke("TestService", "CreateTestObject", values.string("alpha"))
    return obj, functions.expression("ConstantObject", values.uint64(obj.id))


def template_case(connected, functions, case):
    """The procedure of a kind of member, the functions that compute its arguments, the type of
    the call's value, and a function that returns the value the call gave or set."""
    obj, instance = template_object(connected, functions)

    def constant(kind, value):
        return functions.expression(kind, value)

    if case == "procedure":
        return (
            "Int32ToString",
            {0: constant("ConstantInt", values.sint32(42))},
            "string",
            None,
            "42",
        )
    if case == "getter":
        connected.invoke("TestService", "set_StringProperty", values.string("getter"))
        return "get_StringProperty", {}, "string", None, "getter"
    if case == "setter":
        return (
            "set_StringProperty",
            {0: constant("ConstantString", values.string("setter"))},
            "",
            lambda: connected.invoke("TestService", "get_StringProperty"),
            "setter",
        )
    if case == "method":
        return (
            "TestClass_FloatToString",
            {0: instance, 1: constant("ConstantFloat", values.float32(2.5))},
            "string",
            None,
            "alpha2.5",
        )
    if case == "static-method":
        return (
            "TestClass_static_StaticMethod",
            {
                0: constant("ConstantString", values.string("beta")),
                1: constant("ConstantString", values.string("gamma")),
            },
            "string",
            None,
            "staticbetagamma",
        )
    if case == "class-getter":
        connected.invoke(
            "TestService",
            "TestClass_set_IntProperty",
            values.obj(obj),
            values.sint32(7),
        )
        return "TestClass_get_IntProperty", {0: instance}, "sint32", None, 7
    return (
        "TestClass_set_IntProperty",
        {0: instance, 1: constant("ConstantInt", values.sint32(9))},
        "",
        lambda: connected.invoke(
            "TestService", "TestClass_get_IntProperty", values.obj(obj)
        ),
        9,
    )


TEMPLATE_CASES = [
    "procedure",
    "getter",
    "setter",
    "method",
    "static-method",
    "class-getter",
    "class-setter",
]


@profile("functions")
@pytest.mark.parametrize("case", TEMPLATE_CASES)
def test_call_template(connected, functions, case):
    """A client builds a call template for each kind of member: a procedure, a property's getter
    and setter, a method, a static method, and a class property's getter and setter. A function
    that makes the call, with each argument computed by a function, gives the member's value or
    sets it."""
    procedure, arguments, typ, read, expected = template_case(
        connected, functions, case
    )
    function = connected.call_with_arguments(
        "TestService", procedure, [], arguments, template=True
    )
    result = connected.run_function(function, typ)
    if read is not None:
        result = read()
    assert result == expected


@profile("functions")
def test_call_template_message(client, server, scripted_server):
    """A call template names the procedure, carries no arguments, and is built with no
    remote procedure call."""
    scripted = functions_script(client, server, scripted_server)
    try:
        function = Functions(client).expression("ConstantInt", values.sint32(2))
        client.call_with_arguments(
            "TestService", "TestClass_FloatToString", [], {0: function}, template=True
        )
        (call,) = scripted.wait_for_call("Expression_static_CallWithArguments")
        template = KRPC.ProcedureCall.FromString(call.arguments[0].value)
        assert is_call(template, "TestClass_FloatToString"), template
        assert template.service in ("", "TestService"), template
        assert not template.arguments, template
        assert not any(
            is_call(x, "TestClass_FloatToString") for x in scripted.answered_calls()
        )
    finally:
        client.close()


@profile("functions")
def test_call_template_default(connected, functions):
    """A position that ``CallWithArguments`` gives no expression for takes the parameter's
    default."""
    _, instance = template_object(connected, functions)
    function = connected.call_with_arguments(
        "TestService",
        "TestClass_OptionalArguments",
        [],
        {0: instance, 1: functions.expression("ConstantString", values.string("x"))},
        template=True,
    )
    assert connected.run_function(function, "string") == "xfoobarnull"


@profile("functions")
def test_call_with_encoded_arguments(connected, functions):
    """``KRPC.Expression.CallWithArguments`` raises the argument error for a call that carries
    arguments, such as the call the client builds for a stream. Each argument is a function."""
    error = raised(
        lambda: connected.call_with_arguments(
            "TestService",
            "TestClass_static_StaticMethod",
            [values.string("beta"), values.string("gamma")],
            {1: functions.expression("ConstantString", values.string("delta"))},
        )
    )
    assert_argument_error(connected, error)


@profile("functions")
def test_call_template_missing_argument(connected, functions):
    """Building a function over a call template fails with the argument error when a required
    position has no argument, the instance included."""
    _, instance = template_object(connected, functions)
    for arguments in (
        {0: instance},
        {1: functions.expression("ConstantFloat", values.float32(1))},
    ):
        error = raised(
            lambda arguments=arguments: connected.call_with_arguments(
                "TestService", "TestClass_FloatToString", [], arguments, template=True
            )
        )
        assert_argument_error(connected, error)


section("Values")


@profile("functions")
@pytest.mark.parametrize("case", VALUE_TYPES)
def test_value_types(connected, functions, case):
    """A run decodes the function's value at its type. This holds for a floating point
    number, a null, a list, an empty list, a list holding a null, an object, a structure,
    and a list, a dictionary and a tuple that each hold a null object."""
    function, typ, expected = typed_function(connected, functions, case)
    result = connected.run_function(function, typ)
    assert typed_value(connected, typ, result) == expected


@profile("functions", "streams")
@pytest.mark.parametrize("case", VALUE_TYPES)
def test_stream_value_types(connected, functions, case):
    """A stream decodes the function's value at its type, for each type a run decodes."""
    function, typ, expected = typed_function(connected, functions, case)
    stream = connected.add_function_stream(function, typ)
    assert typed_value(connected, typ, stream.get()) == expected


@profile("functions", "function-types")
@pytest.mark.parametrize("case", MISMATCHES)
def test_mismatched_type(connected, functions, case):
    """A run at a type that does not describe the function's value raises the argument
    error. This holds for a tuple of another length, a set read as a list, a dictionary of
    another value type, an enumeration read as an integer, and a list that can hold null
    read as one that cannot."""
    function, typ = mismatched_function(connected, functions, case)
    assert_argument_error(
        connected, raised(lambda: connected.run_function(function, typ))
    )


@profile("functions", "function-types", "streams")
@pytest.mark.parametrize("case", MISMATCHES)
def test_stream_mismatched_type(connected, functions, case):
    """Adding a stream at a type that does not describe the function's value raises the
    argument error, for each mismatch a run rejects."""
    function, typ = mismatched_function(connected, functions, case)
    assert_argument_error(
        connected, raised(lambda: connected.add_function_stream(function, typ))
    )


@profile("functions")
@pytest.mark.parametrize("typ", NOT_NULLABLE)
def test_null_for_non_nullable_type(connected, request, typ):
    """A function whose value is null, run at a type that cannot hold null, raises the
    encoding error. This holds for a ``double`` and for an object."""
    function, _ = null_function(connected, request, typ)
    error = raised(lambda: connected.run_function(function, typ))
    assert_error_kind(connected, error, pb.Error.ENCODING)


@profile("functions", "streams")
@pytest.mark.parametrize("typ", NOT_NULLABLE)
def test_stream_null_for_non_nullable_type(connected, request, typ):
    """Reading a stream of a function whose value is null, at a type that cannot hold null,
    raises the encoding error. This holds for a ``double`` and for an object."""
    function, _ = null_function(connected, request, typ)
    stream = connected.add_function_stream(function, typ)
    assert_error_kind(connected, raised(stream.get), pb.Error.ENCODING)


@profile("callbacks", "functions", "streams")
@pytest.mark.parametrize("typ", NOT_NULLABLE)
def test_null_in_callback(connected, request, typ):
    """A callback on a stream of a function, at a type that cannot hold null, is not called
    for a null value. It is called for the values that follow. This holds for a ``double``
    and for an object."""
    function, set_value = null_function(connected, request, typ)
    raised(lambda: connected.run_function(function, typ))
    stream = connected.add_function_stream(function, typ)
    # The stream has the null value when the callback is added
    raised(stream.get)
    callback = stream.add_callback()
    expected = set_value()
    calls = callback.wait_for_calls(1)
    assert [typed_value(connected, typ, x) for x in calls] == [expected]


section("Flags")

# The expression for each operation on two flags values, built from the two operands
FLAGS_OPERATIONS = {
    "union": (lambda functions, a, b: functions.expression("Or", a, b), 7),
    "intersection": (lambda functions, a, b: functions.expression("And", a, b), 1),
    "symmetric-difference": (
        lambda functions, a, b: functions.expression("ExclusiveOr", a, b),
        6,
    ),
    "difference": (
        lambda functions, a, b: functions.expression(
            "And", a, functions.expression("Not", b)
        ),
        2,
    ),
}


def flags(value):
    """A TestService.TestFlags value."""
    return values.enum("TestService", "TestFlags", value)


def constant_flags(functions, value):
    """A function whose value is a TestService.TestFlags value."""
    return functions.expression(
        "ConstantEnum",
        values.string("TestService"),
        values.string("TestFlags"),
        values.sint32(value),
    )


@profile("functions")
@pytest.mark.parametrize("case", list(FLAGS_OPERATIONS))
def test_flags_operations(connected, functions, case):
    """A function combines two values of a flags enumeration it is passed, with
    ``KRPC.Expression.Or``, ``And`` and ``ExclusiveOr``. ``Not`` gives the declared values
    its operand does not hold, so the difference of two values is ``And`` of the first
    with ``Not`` of the second."""
    build, expected = FLAGS_OPERATIONS[case]
    flags_type = krpc_type(functions, "TestFlags")
    a = functions.parameter("a", flags_type)
    b = functions.parameter("b", flags_type)
    function = functions.lambda_([a, b], build(functions, a, b))
    result = connected.run_function(
        function, "TestFlags", ("TestFlags", flags(3)), ("TestFlags", flags(5))
    )
    assert result == values.Enum(expected), result


@profile("functions")
@pytest.mark.parametrize(("value", "expected"), [(1, True), (2, False), (5, True)])
def test_flags_contains(connected, functions, value, expected):
    """A function tests whether a value of a flags enumeration holds another, as the
    intersection of the two equal to the value tested for."""
    flags_type = krpc_type(functions, "TestFlags")
    a = functions.parameter("a", flags_type)
    b = functions.parameter("b", flags_type)
    contains = functions.expression("Equal", functions.expression("And", b, a), a)
    function = functions.lambda_([a, b], contains)
    result = connected.run_function(
        function, "bool", ("TestFlags", flags(value)), ("TestFlags", flags(5))
    )
    assert result is expected


@profile("functions", "streams")
def test_flags_stream(connected, functions, control, request):
    """A stream of a function that combines values of a flags enumeration follows its
    operands."""
    value = functions.expression(
        "Cast", functions.value(name(request)), krpc_type(functions, "TestFlags")
    )
    function = functions.expression("Or", value, constant_flags(functions, 4))
    stream = connected.add_function_stream(function, "TestFlags")
    assert stream.get() == values.Enum(4)
    control.conformance_service.set_value(name(request), 1)
    assert wait_until(lambda: stream.get() == values.Enum(5))


@profile("functions")
@pytest.mark.parametrize("case", ["two-enumerations", "not-flags", "not-of-not-flags"])
def test_flags_refused(connected, functions, case):
    """Building a function that combines values of two enumerations that differ, or of an
    enumeration that is not a flags enumeration, raises the server's
    ``KRPC.InvalidOperationException``."""
    test_enum = functions.expression(
        "ConstantEnum",
        values.string("TestService"),
        values.string("TestEnum"),
        values.sint32(1),
    )
    if case == "two-enumerations":
        build = lambda: functions.expression(  # noqa: E731
            "Or", constant_flags(functions, 1), test_enum
        )
    elif case == "not-flags":
        build = lambda: functions.expression("Or", test_enum, test_enum)  # noqa: E731
    else:
        build = lambda: functions.expression("Not", test_enum)  # noqa: E731
    error = raised(build)
    assert_server_error_kind(error, "InvalidOperationException")


section(
    "Inheritance",
    "A function works with objects of classes derived from a base class as a program does. "
    "``TestService.Circle`` and ``ConformanceService.Square`` derive from "
    "``TestService.Shape``.",
)


def class_type(functions, service, name):
    """The KRPC.Type of a class."""
    return functions.type("ClassType", values.string(service), values.string(name))


def shapes(connected, functions):
    """A circle and a square, each as a constant of a function typed as its base class."""
    circle = connected.invoke(
        "TestService", "CreateCircle", values.string("round"), values.double(2)
    )
    square = connected.invoke(
        "ConformanceService",
        "Square_static_Create",
        values.string("box"),
        values.double(1),
    )
    shape = class_type(functions, "TestService", "Shape")
    return tuple(
        functions.expression(
            "Cast",
            functions.expression("ConstantObject", values.uint64(x.id)),
            shape,
        )
        for x in (circle, square)
    )


@profile("functions")
def test_function_derived_argument(connected, functions):
    """A function passes an object where its base class is expected, and calls a member the
    class inherits through the procedure of its base class."""
    circle = connected.invoke(
        "TestService", "CreateCircle", values.string("round"), values.double(2)
    )
    obj = functions.expression("ConstantObject", values.uint64(circle.id))
    describe = connected.call_with_arguments(
        "TestService", "DescribeShape", [], {0: obj}, template=True
    )
    assert connected.run_function(describe, "string") == "circle round"
    get_name = connected.call_with_arguments(
        "TestService", "Shape_get_Name", [], {0: obj}, template=True
    )
    assert connected.run_function(get_name, "string") == "round"


@profile("functions")
def test_is_instance(connected, functions):
    """``KRPC.Expression.IsInstance`` tells whether an object is an object of a class, or of a
    class derived from it. A null is not."""
    circle, square = shapes(connected, functions)
    shape_type = class_type(functions, "TestService", "Shape")
    circle_type = class_type(functions, "TestService", "Circle")
    cases = [
        (circle, circle_type, True),
        (circle, shape_type, True),
        (square, circle_type, False),
        (square, shape_type, True),
        (functions.expression("ConstantNull", shape_type), circle_type, False),
    ]
    for value, typ, expected in cases:
        function = functions.expression("IsInstance", value, typ)
        assert connected.run_function(function, "bool") is expected


@profile("functions")
def test_cast_to_derived_class(connected, functions):
    """``KRPC.Expression.Cast`` casts an object to a class derived from its class. Casting an
    object of another class raises ``KRPC.InvalidOperationException`` when the function
    runs, whose message names the class."""
    circle, square = shapes(connected, functions)
    circle_type = class_type(functions, "TestService", "Circle")
    radius = connected.call_with_arguments(
        "TestService",
        "Circle_get_Radius",
        [],
        {0: functions.expression("Cast", circle, circle_type)},
        template=True,
    )
    assert connected.run_function(radius, "double") == 2
    wrong = connected.call_with_arguments(
        "TestService",
        "Circle_get_Radius",
        [],
        {0: functions.expression("Cast", square, circle_type)},
        template=True,
    )
    error = raised(lambda: connected.run_function(wrong, "double"))
    assert_server_error_kind(error, "InvalidOperationException")
    assert "TestService.Circle" in error.message
