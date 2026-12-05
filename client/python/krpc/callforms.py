"""Recognition of a lambda or a def that is one remote procedure call, so that it
is sent as that call, as the getattr and setattr forms are, and is not compiled
into a server side function."""

from __future__ import annotations

import ast
import inspect
import threading
import weakref
from collections.abc import Callable
from types import CodeType

from krpc.error import CompilationError
from krpc.functioncompiler import UNRESOLVED, free_name_value, parse_function

# A remote procedure, getattr or setattr, then the arguments get_call takes with it
CallForm = tuple[Callable[..., object], tuple[object, ...], dict[str, object]]

_MISSING = object()


class _NotOneCall(Exception):
    """The function is not one remote procedure call."""


def call_form(
    func: object, args: tuple[object, ...], kwargs: dict[str, object]
) -> CallForm | None:
    """The form of get_call that makes the same remote procedure call as the
    function, given the arguments it is passed, or None when the function is not
    one call. A lambda reading a property, or calling a method with arguments
    that are names, constants and values the client holds, is that call. A def
    whose body is one assignment to a property is the property's setter, with
    its parameter, if it has one, as the value. Raises TypeError for arguments
    that do not bind to the function's parameters, as calling it would."""
    if not inspect.isfunction(func):
        return None
    shape = _shape(func)
    if shape is None:
        return None
    code = func.__code__
    if code.co_argcount or code.co_kwonlyargcount:
        bound = inspect.signature(func).bind(*args, **kwargs)
        bound.apply_defaults()
        arguments = list(bound.arguments.values())
    elif args or kwargs:
        raise TypeError(f"{func.__name__}() takes no arguments")
    else:
        arguments = []
    try:
        return _form(func, *shape, arguments)
    except _NotOneCall:
        return None


# The member a function's body reads, calls or assigns to, and the value a setter
# assigns, by the function's code. Finding them parses the function's source file
_SHAPES: weakref.WeakKeyDictionary[
    CodeType, tuple[ast.Attribute | ast.Call, ast.expr | None] | None
] = weakref.WeakKeyDictionary()
_SHAPES_LOCK = threading.Lock()


def _shape(
    func: Callable[..., object],
) -> tuple[ast.Attribute | ast.Call, ast.expr | None] | None:
    """The target and value of a function that can be one call, or None."""
    code = func.__code__
    with _SHAPES_LOCK:
        if code in _SHAPES:
            return _SHAPES[code]
    shape = _find_shape(func)
    with _SHAPES_LOCK:
        _SHAPES[code] = shape
    return shape


def _find_shape(
    func: Callable[..., object],
) -> tuple[ast.Attribute | ast.Call, ast.expr | None] | None:
    try:
        node = parse_function(func)
    except CompilationError:
        return None
    if isinstance(node, ast.Lambda):
        target, value, parameters = node.body, None, node.args
    else:
        target, value, parameters = _assignment(node)
    if not _takes_only_the_value(parameters, value):
        return None
    if isinstance(target, ast.Attribute) or (
        isinstance(target, ast.Call) and isinstance(target.func, ast.Attribute)
    ):
        return target, value
    return None


def _assignment(
    node: ast.FunctionDef,
) -> tuple[ast.expr | None, ast.expr | None, ast.arguments]:
    """The target and value of the one assignment a def's body makes, after any
    docstring, or a target of None."""
    body = node.body
    if (
        len(body) > 1
        and isinstance(body[0], ast.Expr)
        and isinstance(body[0].value, ast.Constant)
        and isinstance(body[0].value.value, str)
    ):
        body = body[1:]
    if (
        node.decorator_list
        or len(body) != 1
        or not isinstance(body[0], ast.Assign)
        or len(body[0].targets) != 1
        or not isinstance(body[0].targets[0], ast.Attribute)
    ):
        return None, None, node.args
    return body[0].targets[0], body[0].value, node.args


def _takes_only_the_value(arguments: ast.arguments, value: ast.expr | None) -> bool:
    """Whether a function's parameters are none, or one that is the value a
    setter assigns."""
    names = arguments.posonlyargs + arguments.args + arguments.kwonlyargs
    if arguments.vararg or arguments.kwarg or len(names) > 1:
        return False
    if not names:
        return True
    return isinstance(value, ast.Name) and value.id == names[0].arg


def _form(
    func: Callable[..., object],
    target: ast.Attribute | ast.Call,
    value: ast.expr | None,
    arguments: list[object],
) -> CallForm:
    """The call form of a function's shape, given the value bound to its one
    parameter, if it has one."""
    if isinstance(target, ast.Call):
        method = target.func
        assert isinstance(method, ast.Attribute)
        owner = _held(func, method.value)
        if not hasattr(owner, "_build_call__" + method.attr) or isinstance(
            inspect.getattr_static(owner, method.attr, None), property
        ):
            raise _NotOneCall
        if any(keyword.arg is None for keyword in target.keywords):
            raise _NotOneCall
        positional = tuple(_read(func, argument) for argument in target.args)
        keywords = {
            str(keyword.arg): _read(func, keyword.value) for keyword in target.keywords
        }
        return getattr(owner, method.attr), positional, keywords
    owner = _held(func, target.value)
    if not isinstance(inspect.getattr_static(owner, target.attr, None), property):
        raise _NotOneCall
    if value is None:
        if not hasattr(owner, "_build_call__" + target.attr):
            raise _NotOneCall
        return getattr, (owner, target.attr), {}
    if not hasattr(owner, "_build_call_set__" + target.attr):
        raise _NotOneCall
    # The value is the one parameter, when the def has one
    setting = arguments[0] if arguments else _read(func, value)
    return setattr, (owner, target.attr, setting), {}


def _held(func: Callable[..., object], node: ast.expr) -> object:
    """A value the client holds: a name, or attributes of it that are not
    descriptors, such as a service of a captured connection or an enumeration
    value. Remote properties and methods are descriptors, and reading a
    non-descriptor runs no code, so it never makes a remote procedure call."""
    if isinstance(node, ast.Name):
        return _read(func, node)
    if not isinstance(node, ast.Attribute):
        raise _NotOneCall
    base = _held(func, node.value)
    value = inspect.getattr_static(base, node.attr, _MISSING)
    if value is _MISSING or hasattr(type(value), "__get__"):
        raise _NotOneCall
    return value


def _read(func: Callable[..., object], node: ast.expr) -> object:
    """The value of an argument that only reads names, constants and values the
    client holds: a captured name, a global or a builtin."""
    if isinstance(node, ast.Constant):
        return node.value
    if (
        isinstance(node, ast.UnaryOp)
        and isinstance(node.op, (ast.USub, ast.UAdd))
        and isinstance(node.operand, ast.Constant)
        and isinstance(node.operand.value, (int, float))
    ):
        return (
            -node.operand.value if isinstance(node.op, ast.USub) else node.operand.value
        )
    if isinstance(node, ast.Name):
        try:
            value = free_name_value(func, node.id)
        except ValueError as exc:
            raise _NotOneCall from exc
        if value is UNRESOLVED:
            raise _NotOneCall
        return value
    if isinstance(node, ast.Attribute):
        return _held(func, node)
    if isinstance(node, (ast.Tuple, ast.List, ast.Set)):
        elements = [_read(func, element) for element in node.elts]
        if isinstance(node, ast.Tuple):
            return tuple(elements)
        return elements if isinstance(node, ast.List) else set(elements)
    raise _NotOneCall
