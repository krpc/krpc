package main

import (
	"context"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
)

// Calls a procedure through the generated stubs. The dispatch of each service is generated
// by clientgen.
func invoke(ctx context.Context, conn *krpc.Connection, c *testee.Invoke) (*testee.Value, error) {
	if c.Through != nil {
		return nil, unsupported("Go calls a static method through its package")
	}
	switch c.Service {
	case "KRPC":
		return invokeKRPC(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	case "TestService":
		return invokeTestService(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	case "ConformanceService":
		return invokeConformanceService(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	}
	return nil, unsupported("the testee cannot call service " + c.Service)
}
