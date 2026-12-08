package krpc

import (
	"errors"
	"fmt"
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

// RPCError is an error a procedure call raised on the server.
type RPCError struct {
	// The service and name of the exception, when the service lists it, or empty.
	Service string
	Name    string
	// The description of the error.
	Description string
	// The stack trace on the server, when the server's verbose errors setting is on.
	StackTrace string
}

// Error is the description, after the service and name of the exception when it has
// them, and before the stack trace when there is one.
func (e *RPCError) Error() string {
	message := e.Description
	if e.StackTrace != "" {
		message += "\nServer stack trace:\n" + e.StackTrace
	}
	if e.Service != "" || e.Name != "" {
		message = e.Service + "." + e.Name + ": " + message
	}
	return message
}

// EncodingError is a value that failed to encode or decode.
type EncodingError struct {
	Message string
}

func (e *EncodingError) Error() string {
	return "krpc: " + e.Message
}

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
