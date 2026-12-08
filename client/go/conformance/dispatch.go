package main

import (
	"context"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
)

// The dispatch of a service, which clientgen generates, and which its file registers
type serviceDispatch struct {
	invoke       func(context.Context, *krpc.Connection, string, []*testee.Value, bool) (*testee.Value, error)
	addStream    func(context.Context, *krpc.Connection, string, []*testee.Value, bool) (streamHandle, error)
	call         func(context.Context, *krpc.Connection, string, []*testee.Value, bool) (krpc.Procedure, error)
	callTemplate func(string) (krpc.CallTemplate, error)
}

var services = map[string]serviceDispatch{}

// The dispatch of the service of a procedure
func serviceOf(service string) (serviceDispatch, error) {
	if s, ok := services[service]; ok {
		return s, nil
	}
	return serviceDispatch{}, unsupported("the testee has no service " + service)
}

// The dispatch of the service of an invoke, which Go makes through the stubs of the service
func dispatchOf(c *testee.Invoke) (serviceDispatch, error) {
	if c.Through != nil {
		return serviceDispatch{}, unsupported("Go calls a static method through its package")
	}
	return serviceOf(c.Service)
}

// Calls a procedure through the generated stubs
func invoke(ctx context.Context, conn *krpc.Connection, c *testee.Invoke) (*testee.Value, error) {
	s, err := dispatchOf(c)
	if err != nil {
		return nil, err
	}
	return s.invoke(ctx, conn, c.Procedure, c.Arguments, c.Bound)
}
