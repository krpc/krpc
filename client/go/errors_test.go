package krpc

import (
	"errors"
	"testing"

	"github.com/krpc/krpc-go/internal/schema"
)

type testException struct{ *ServerError }

func (e *testException) Unwrap() error { return e.ServerError }

func TestExceptionTypes(t *testing.T) {
	RegisterException("Test", "TestException", func(e *ServerError) error { return &testException{e} })
	err := serverError(&schema.Error{Service: "Test", Exception: "TestException", Description: "Oops"})
	var typed *testException
	var server *ServerError
	var remote RemoteError
	if !errors.As(err, &typed) || !errors.As(err, &server) || !errors.As(err, &remote) {
		t.Fatalf("%T is not the exception type, a server error and a remote error", err)
	}
	if err.Error() != "Oops" {
		t.Errorf("message %q", err.Error())
	}
	// An exception with no type names itself in the message
	err = serverError(&schema.Error{Service: "Test", Exception: "Other", Description: "Oops"})
	if err.Error() != "Test.Other: Oops" {
		t.Errorf("message %q", err.Error())
	}
	if errors.As(&UsageError{}, &remote) {
		t.Error("an argument error is a remote error")
	}
}
