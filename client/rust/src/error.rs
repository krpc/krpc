use std::fmt;
use std::sync::Arc;

use crate::schema;

/// The result of a call to the server, or of another operation of the client.
pub type Result<T> = std::result::Result<T, Error>;

/// An error from the server, from the connection, or from the client.
#[derive(Clone, Debug)]
#[non_exhaustive]
pub enum Error {
    /// A failure to connect, or the end of a connection.
    Connection(ConnectionError),
    /// An error a procedure call raised on the server.
    Server(ServerError),
    /// A stream or event that was removed, or that cannot be added.
    Stream(StreamError),
    /// A value the client cannot encode or decode.
    Encoding(EncodingError),
    /// An argument the client cannot pass, such as a call through a null object.
    Argument(ArgumentError),
}

impl fmt::Display for Error {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            Error::Connection(e) => e.fmt(f),
            Error::Server(e) => e.fmt(f),
            Error::Stream(e) => e.fmt(f),
            Error::Encoding(e) => e.fmt(f),
            Error::Argument(e) => e.fmt(f),
        }
    }
}

impl std::error::Error for Error {
    fn source(&self) -> Option<&(dyn std::error::Error + 'static)> {
        match self {
            Error::Connection(e) => e.source(),
            _ => None,
        }
    }
}

/// The status of a connection response other than OK.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash)]
#[non_exhaustive]
pub enum ConnectionStatus {
    /// The connection request was malformed.
    MalformedMessage,
    /// The connection request did not arrive in time.
    Timeout,
    /// The server speaks another protocol version.
    WrongProtocolVersion,
    /// The player denied the connection.
    Denied,
    /// A status the enumeration does not declare, by its number.
    Other(i32),
}

impl ConnectionStatus {
    pub(crate) fn from_i32(value: i32) -> Self {
        use schema::connection_response::Status;
        match Status::try_from(value) {
            Ok(Status::MalformedMessage) => Self::MalformedMessage,
            Ok(Status::Timeout) => Self::Timeout,
            Ok(Status::WrongProtocolVersion) => Self::WrongProtocolVersion,
            Ok(Status::Denied) => Self::Denied,
            _ => Self::Other(value),
        }
    }

    /// The name of the status in the protocol, such as `DENIED`.
    pub fn name(&self) -> String {
        match self {
            Self::MalformedMessage => "MALFORMED_MESSAGE".into(),
            Self::Timeout => "TIMEOUT".into(),
            Self::WrongProtocolVersion => "WRONG_PROTOCOL_VERSION".into(),
            Self::Denied => "DENIED".into(),
            Self::Other(x) => x.to_string(),
        }
    }
}

/// The reason a connection ended, from the server's disconnect message.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash)]
#[non_exhaustive]
pub enum DisconnectReason {
    /// The other side closed the connection.
    Closed,
    /// The server stopped.
    ServerStopped,
    /// The player removed the client.
    Removed,
    /// A message was malformed.
    MalformedMessage,
    /// A message broke the protocol.
    ProtocolError,
    /// A message did not arrive in time.
    Timeout,
    /// A reason the enumeration does not declare, by its number.
    Other(i32),
}

impl DisconnectReason {
    pub(crate) fn from_i32(value: i32) -> Self {
        use schema::disconnect::Reason;
        match Reason::try_from(value) {
            Ok(Reason::Closed) => Self::Closed,
            Ok(Reason::ServerStopped) => Self::ServerStopped,
            Ok(Reason::Removed) => Self::Removed,
            Ok(Reason::MalformedMessage) => Self::MalformedMessage,
            Ok(Reason::ProtocolError) => Self::ProtocolError,
            Ok(Reason::Timeout) => Self::Timeout,
            _ => Self::Other(value),
        }
    }

    /// The name of the reason in the protocol, such as `SERVER_STOPPED`.
    pub fn name(&self) -> String {
        match self {
            Self::Closed => "CLOSED".into(),
            Self::ServerStopped => "SERVER_STOPPED".into(),
            Self::Removed => "REMOVED".into(),
            Self::MalformedMessage => "MALFORMED_MESSAGE".into(),
            Self::ProtocolError => "PROTOCOL_ERROR".into(),
            Self::Timeout => "TIMEOUT".into(),
            Self::Other(x) => x.to_string(),
        }
    }
}

/// A failure to connect, or the end of a connection.
#[derive(Clone, Debug)]
pub struct ConnectionError {
    /// What went wrong.
    pub message: String,
    /// The status of the connection response, other than OK.
    pub status: Option<ConnectionStatus>,
    /// The reason in the disconnect that ended the connection.
    pub reason: Option<DisconnectReason>,
    /// The error that caused this one, such as a failed write.
    pub cause: Option<Arc<dyn std::error::Error + Send + Sync>>,
}

impl ConnectionError {
    pub(crate) fn new(message: impl Into<String>) -> Self {
        Self {
            message: message.into(),
            status: None,
            reason: None,
            cause: None,
        }
    }

    pub(crate) fn caused_by(
        message: impl Into<String>,
        cause: impl std::error::Error + Send + Sync + 'static,
    ) -> Self {
        Self {
            cause: Some(Arc::new(cause)),
            ..Self::new(message)
        }
    }

    fn source(&self) -> Option<&(dyn std::error::Error + 'static)> {
        self.cause
            .as_deref()
            .map(|x| x as &(dyn std::error::Error + 'static))
    }
}

impl fmt::Display for ConnectionError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match &self.cause {
            Some(cause) => write!(f, "{}: {}", self.message, cause),
            None => f.write_str(&self.message),
        }
    }
}

impl From<ConnectionError> for Error {
    fn from(e: ConnectionError) -> Self {
        Error::Connection(e)
    }
}

/// An error a procedure call raised on the server.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct ServerError {
    /// The service of the exception, when the service lists it.
    pub service: String,
    /// The name of the exception, when the service lists it.
    pub name: String,
    /// The description of the error.
    pub description: String,
    /// The stack trace on the server, when the server's verbose errors setting is on.
    pub stack_trace: String,
}

impl fmt::Display for ServerError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        if !self.service.is_empty() || !self.name.is_empty() {
            write!(f, "{}.{}: ", self.service, self.name)?;
        }
        f.write_str(&self.description)?;
        if !self.stack_trace.is_empty() {
            write!(f, "\nServer stack trace:\n{}", self.stack_trace)?;
        }
        Ok(())
    }
}

/// A stream or event that was removed, or that cannot be added.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct StreamError {
    /// What went wrong.
    pub message: String,
}

impl fmt::Display for StreamError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.write_str(&self.message)
    }
}

/// A value the client cannot encode or decode.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct EncodingError {
    /// What went wrong.
    pub message: String,
}

impl fmt::Display for EncodingError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.write_str(&self.message)
    }
}

/// An argument the client cannot pass.
#[derive(Clone, Debug, PartialEq, Eq)]
pub struct ArgumentError {
    /// What went wrong.
    pub message: String,
}

impl fmt::Display for ArgumentError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.write_str(&self.message)
    }
}

pub(crate) fn encoding_error(message: impl Into<String>) -> Error {
    Error::Encoding(EncodingError {
        message: message.into(),
    })
}

pub(crate) fn argument_error(message: impl Into<String>) -> Error {
    Error::Argument(ArgumentError {
        message: message.into(),
    })
}

/// The error of a call's result, as the client raises it
pub(crate) fn server_error(e: &schema::Error) -> Error {
    // The server removes a stream with this exception, which the client raises as its own
    if e.service == "KRPC" && e.exception == "StreamRemovedException" {
        return Error::Stream(StreamError {
            message: e.description.clone(),
        });
    }
    Error::Server(ServerError {
        service: e.service.clone(),
        name: e.exception.clone(),
        description: e.description.clone(),
        stack_trace: e.stack_trace.clone(),
    })
}
