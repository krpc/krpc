package krpc

import (
	"errors"
	"fmt"

	"github.com/krpc/krpc-go/internal/schema"
)

// ConnectionStatus is the status of a connection the server refused, such as "DENIED".
type ConnectionStatus string

// The statuses of a refused connection.
const (
	StatusMalformedMessage     ConnectionStatus = "MALFORMED_MESSAGE"
	StatusTimeout              ConnectionStatus = "TIMEOUT"
	StatusWrongProtocolVersion ConnectionStatus = "WRONG_PROTOCOL_VERSION"
	StatusDenied               ConnectionStatus = "DENIED"
)

// DisconnectReason is the reason a connection ended, such as "SERVER_STOPPED".
type DisconnectReason string

// The reasons a connection ends.
const (
	ReasonClosed           DisconnectReason = "CLOSED"
	ReasonServerStopped    DisconnectReason = "SERVER_STOPPED"
	ReasonRemoved          DisconnectReason = "REMOVED"
	ReasonMalformedMessage DisconnectReason = "MALFORMED_MESSAGE"
	ReasonProtocolError    DisconnectReason = "PROTOCOL_ERROR"
	ReasonTimeout          DisconnectReason = "TIMEOUT"
)

// ConnectionError is a failure to connect, or the end of a connection.
type ConnectionError struct {
	Message string
	// The status the server refused the connection with, or empty.
	Status ConnectionStatus
	// The reason in the disconnect that ended the connection, or empty when it ended
	// without one.
	Reason DisconnectReason
	// The error that caused this one, such as a failed write, or nil.
	Err error
	// Whether the program closed the connection
	closed bool
}

func (e *ConnectionError) Error() string {
	if e.Err != nil {
		return fmt.Sprintf("krpc: %s: %v", e.Message, e.Err)
	}
	return "krpc: " + e.Message
}

func (e *ConnectionError) Unwrap() error { return e.Err }

// Is reports whether the error is ErrClosed: the error of a use of a connection after its
// Close, which has no cause.
func (e *ConnectionError) Is(target error) bool {
	return target == ErrClosed && e.closed
}

// ErrClosed matches, with errors.Is, the error of a call, stream or wait after the
// connection's Close. A connection that ended before its Close keeps the error it ended
// with.
var ErrClosed = errors.New("krpc: use of a closed connection")

func (e *ConnectionError) remoteError() {}

// RemoteError is the interface every error of the client's own implements: a
// [ConnectionError], a [ServerError] and the service exception types that wrap it, a
// [StreamError] and an [EncodingError]. Match it with errors.As. A [UsageError] is not a
// RemoteError, as it is raised before any call is made.
type RemoteError interface {
	error
	remoteError()
}

// ServerError is an error a procedure call raised on the server. An exception a service
// lists is raised as the type its package generates for it, which wraps a ServerError.
type ServerError struct {
	// The service and name of the exception, when the service lists it, or empty.
	Service string
	Name    string
	// The description of the error.
	Description string
	// The stack trace on the server, when the server's verbose errors setting is on.
	StackTrace string
	// Whether the error is wrapped in the type of its exception
	typed bool
}

// Error is the description, followed by the stack trace when there is one. An exception with
// no type in the client starts with its service and name.
func (e *ServerError) Error() string {
	message := e.Description
	if e.StackTrace != "" {
		message += "\nServer stack trace:\n" + e.StackTrace
	}
	if !e.typed && (e.Service != "" || e.Name != "") {
		message = e.Service + "." + e.Name + ": " + message
	}
	return message
}

func (e *ServerError) remoteError() {}

// The constructors of the exception types, by service and name
var exceptions = map[[2]string]func(*ServerError) error{}

// RegisterException registers the type of an exception a service lists, so that a call
// raising it returns that type. The generated packages call it as they initialize. It is
// safe to call only during package initialization, as calls read the registry unlocked.
func RegisterException(service, name string, wrap func(*ServerError) error) {
	exceptions[[2]string{service, name}] = wrap
}

func serverError(e *schema.Error) error {
	// The server removes a stream with this exception, which the client raises as its own
	if e.Service == "KRPC" && e.Exception == "StreamRemovedException" {
		return &StreamError{Message: e.Description}
	}
	err := &ServerError{
		Service:     e.Service,
		Name:        e.Exception,
		Description: e.Description,
		StackTrace:  e.StackTrace,
	}
	if wrap, ok := exceptions[[2]string{e.Service, e.Exception}]; ok {
		err.typed = true
		return wrap(err)
	}
	return err
}

// EncodingError is a value that failed to encode or decode.
type EncodingError struct {
	Message string
}

func (e *EncodingError) Error() string {
	return "krpc: " + e.Message
}

func (e *EncodingError) remoteError() {}

// UsageError is a misuse of the client that it rejects before it makes a call, such as a
// null object passed where the parameter cannot hold null.
type UsageError struct {
	Message string
}

func (e *UsageError) Error() string {
	return "krpc: " + e.Message
}

func encodingError(format string, args ...any) error {
	return &EncodingError{Message: fmt.Sprintf(format, args...)}
}

func usageError(format string, args ...any) error {
	return &UsageError{Message: fmt.Sprintf(format, args...)}
}
