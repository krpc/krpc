from __future__ import annotations

import getpass
import inspect
import math
import os
import sys
import tempfile
from collections.abc import Callable
from typing import TYPE_CHECKING, Concatenate, Generic, ParamSpec, TypeVar, cast

from krpc.connection import Connection
from krpc.decoder import Decoder
from krpc.encoder import Encoder
from krpc.error import ConnectionError
from krpc.schema.KRPC_pb2 import (
    ConnectionRequest,
    ConnectionResponse,
    Message,
)
from krpc.session import DEFAULT_STALL_TIMEOUT, disconnect_reason_name
from krpc.transport import (
    LocalTransport,
    MalformedSize,
    ReadTimeout,
    TCPIPTransport,
    Transport,
)
from krpc.types import RemoteObject
from krpc.version import __version__
from krpc.waits import wait_ticks as wait_ticks
from krpc.waits import wait_until as wait_until

if TYPE_CHECKING:
    from krpc.ksp import KSPConnection

DEFAULT_ADDRESS = "127.0.0.1"
DEFAULT_PORT = 50000
# An empty path stands for the server's own default path, which is worked out when the
# connection is made
DEFAULT_PATH = ""
DEFAULT_HANDSHAKE_TIMEOUT = 5.0
PROTOCOL_VERSION = 3


def _default_path() -> str:
    """The default socket path, matching the one the server uses unless it was configured
    with another. Windows has no runtime directory for this, so its per-user application
    data directory stands in. The fallback is a fixed path in /tmp, as TMPDIR moves the
    temporary directory for the client and not the server."""
    windows = sys.platform == "win32"
    directory = os.environ.get("LOCALAPPDATA" if windows else "XDG_RUNTIME_DIR")
    if directory:
        return os.path.join(directory, "krpc.sock")
    temporary = tempfile.gettempdir() if windows else "/tmp"
    return os.path.join(temporary, "krpc-" + getpass.getuser() + ".sock")


def _connect_tcpip(
    connection_type: type[Connection],
    name: str | None = None,
    address: str = DEFAULT_ADDRESS,
    port: int = DEFAULT_PORT,
    timeout: float | None = None,
    handshake_timeout: float | None = DEFAULT_HANDSHAKE_TIMEOUT,
    stall_timeout: float | None = DEFAULT_STALL_TIMEOUT,
) -> Connection:
    """
    Connect to a kRPC server on the specified IP address and port number.
    Optionally give the kRPC server the supplied name to identify the client.
    Gives up after timeout seconds of waiting for a connection, or waits for as long
    as the operating system does if it is None. Gives up after handshake_timeout seconds of waiting for the server
    to accept the connection, or waits indefinitely if it is None, such as for a
    server that asks the player to approve each connection. Fails the connection when a message from the server
    receives no new byte for stall_timeout seconds once it has started to arrive,
    or never if it is None.
    """

    _check_timeouts(
        timeout=timeout,
        handshake_timeout=handshake_timeout,
        stall_timeout=stall_timeout,
    )
    transport = TCPIPTransport(address, port, None if timeout == math.inf else timeout)
    return _connect(connection_type, name, transport, handshake_timeout, stall_timeout)


def _connect_local(
    connection_type: type[Connection],
    name: str | None = None,
    path: str = DEFAULT_PATH,
    handshake_timeout: float | None = DEFAULT_HANDSHAKE_TIMEOUT,
    stall_timeout: float | None = DEFAULT_STALL_TIMEOUT,
) -> Connection:
    """
    Connect to a kRPC server on the same machine, over a unix domain socket named by
    the given path; an empty path stands for the one the server uses by default.
    Optionally give the kRPC server the supplied name to identify the client. Gives
    up after handshake_timeout seconds of waiting for the server to accept the
    connection, or waits indefinitely if it is None. See connect for the stall
    timeout.
    """

    _check_timeouts(handshake_timeout=handshake_timeout, stall_timeout=stall_timeout)
    transport = LocalTransport(path or _default_path())
    return _connect(connection_type, name, transport, handshake_timeout, stall_timeout)


_ConnectionT = TypeVar("_ConnectionT", bound=Connection)
_OtherConnectionT = TypeVar("_OtherConnectionT", bound=Connection)
_P = ParamSpec("_P")


def _default_connection_type() -> type[Connection]:
    """The connection type of a connect function that is not indexed. The KSP services' modules are
    imported on the first connect, so that importing krpc imports no generated module."""
    from krpc.ksp import KSPConnection

    return KSPConnection


class _Connector(Generic[_P, _ConnectionT]):
    """A connect function. Indexed with a subclass of Connection, such as the connection type a
    generated module declares for its service, it connects with a client of that type. Not
    indexed, it connects with a KSPConnection."""

    def __init__(
        self,
        name: str,
        connect: Callable[Concatenate[type[Connection], _P], Connection],
        connection_type: type[_ConnectionT] | None,
    ) -> None:
        self._connect = connect
        self._connection_type = connection_type
        # The name, documentation and signature of the connect function, without its client
        # type parameter, for help() and inspect
        self.__name__ = self.__qualname__ = name
        self.__module__ = __name__
        self.__doc__ = connect.__doc__
        signature = inspect.signature(connect)
        self.__signature__ = signature.replace(
            parameters=list(signature.parameters.values())[1:]
        )

    def __call__(self, *args: _P.args, **kwargs: _P.kwargs) -> _ConnectionT:
        connection_type = self._connection_type or _default_connection_type()
        return cast(_ConnectionT, self._connect(connection_type, *args, **kwargs))

    def __getitem__(
        self, connection_type: type[_OtherConnectionT]
    ) -> _Connector[_P, _OtherConnectionT]:
        return _Connector(self.__name__, self._connect, connection_type)

    def __repr__(self) -> str:
        return "<connect function %s.%s>" % (self.__module__, self.__name__)


if TYPE_CHECKING:
    connect = _Connector("connect", _connect_tcpip, KSPConnection)
    connect_local = _Connector("connect_local", _connect_local, KSPConnection)
else:
    connect = _Connector("connect", _connect_tcpip, None)
    connect_local = _Connector("connect_local", _connect_local, None)


def get_object_id(obj: RemoteObject) -> int:
    """
    The identifier of a remote object on the server, e.g. to pass to
    Expression.constant_object. Raises ValueError if the object is None.
    """
    if obj is None:
        raise ValueError("The object is None")
    return obj._object_id


def _check_timeouts(**timeouts: float | None) -> None:
    """Raise ValueError for a timeout that is not positive, including NaN."""
    for name, timeout in timeouts.items():
        if timeout is not None and not timeout > 0:
            raise ValueError("%s must be positive, or None, not %r" % (name, timeout))


def _connect(
    connection_type: type[Connection],
    name: str | None,
    transport: Transport,
    handshake_timeout: float | None,
    stall_timeout: float | None,
) -> Connection:
    """Perform the connection handshake over an already built transport. The
    handshake is the same whatever carries it."""
    try:
        transport.connect()
    except OSError as exn:
        raise ConnectionError("Failed to connect to the server: %s" % exn) from exn
    try:
        response = _handshake(name, transport, handshake_timeout)
    except BaseException:
        transport.close()
        raise
    if response.status != ConnectionResponse.OK:
        transport.close()
        try:
            status = ConnectionResponse.Status.Name(response.status)
        except ValueError:
            status = str(response.status)
        message = "The server refused the connection (%s)" % status
        if response.message:
            message += ": " + response.message
        raise ConnectionError(message, status=status)
    if response.protocol_version != PROTOCOL_VERSION:
        transport.close()
        raise ConnectionError(
            f"The server does not support protocol version {PROTOCOL_VERSION}. Use a "
            "client from the same kRPC release as the server."
        )
    try:
        return connection_type(transport, stall_timeout)
    except BaseException:
        transport.close()
        raise


def _handshake(
    name: str | None,
    transport: Transport,
    timeout: float | None,
) -> ConnectionResponse:
    """Send the connection request, and read the server's response to it."""
    request = ConnectionRequest()
    request.protocol_version = PROTOCOL_VERSION
    if name is not None:
        request.client_name = name
    # The handshake timeout covers the whole response, and the stall timeout applies
    # from the next message
    try:
        transport.send_message(Message(connection_request=request))
        data = transport.receive_message_data(timeout)
    except ReadTimeout as exn:
        raise ConnectionError(
            "The server did not answer the connection request within %g seconds"
            % timeout
        ) from exn
    except (OSError, MalformedSize) as exn:
        raise ConnectionError("Connection failed: %s" % exn) from exn
    try:
        message = Message.FromString(data)
    except Exception as exn:
        raise ConnectionError(
            "Failed to parse the server's response to the connection request"
        ) from exn
    case = message.WhichOneof("content")
    if case == "connection_response":
        return message.connection_response
    if case == "disconnect":
        reason = disconnect_reason_name(message.disconnect.reason)
        text = "The server ended the connection (%s)" % reason
        if message.disconnect.message:
            text += ": " + message.disconnect.message
        raise ConnectionError(text, reason=reason)
    raise ConnectionError(
        "Expected a response to the connection request, got %s"
        % (case or "a message of an unknown kind")
    )
