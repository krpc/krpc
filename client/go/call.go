package krpc

import (
	"context"
	"slices"

	"github.com/krpc/krpc-go/internal/schema"
)

// Argument is an argument of a call, encoded. The generated packages build them with Arg.
type Argument struct {
	argument *schema.Argument
	err      error
}

// Arg encodes the argument at a position of a procedure's parameters.
func Arg[T any](position uint32, codec Codec[T], value T) Argument {
	if codec.nullable && codec.null(value) {
		return Argument{argument: &schema.Argument{Position: position, IsNull: true}}
	}
	data, err := codec.Encode(value)
	if err != nil {
		return Argument{err: err}
	}
	return Argument{argument: &schema.Argument{Position: position, Value: data}}
}

func procedureCall(service, procedure string, args []Argument) (*schema.ProcedureCall, error) {
	call := &schema.ProcedureCall{
		Service:   service,
		Procedure: procedure,
		Arguments: make([]*schema.Argument, 0, len(args)),
	}
	for _, arg := range args {
		if arg.err != nil {
			return nil, arg.err
		}
		// A later option for a position replaces an earlier one
		i := slices.IndexFunc(call.Arguments, func(a *schema.Argument) bool {
			return a.Position == arg.argument.Position
		})
		if i >= 0 {
			call.Arguments[i] = arg.argument
			continue
		}
		call.Arguments = append(call.Arguments, arg.argument)
	}
	return call, nil
}

// Calls a procedure, and returns its result, or the error it raised
func call(ctx context.Context, conn *Connection, service, procedure string, args []Argument) (*schema.ProcedureResult, error) {
	call, err := procedureCall(service, procedure, args)
	if err != nil {
		return nil, err
	}
	result, err := conn.invoke(ctx, call)
	if err != nil {
		return nil, err
	}
	if result.Error != nil {
		return nil, serverError(result.Error)
	}
	return result, nil
}

// Procedure is a call that a member of the KRPC service takes, such as
// KRPC.Expression.Call.
type Procedure interface {
	procedureCall() (*schema.ProcedureCall, error)
}

// ProcedureCodec is the codec of a call a procedure takes. A call is never a result, so it
// has no decoding.
var ProcedureCodec = Codec[Procedure]{
	isNull: func(p Procedure) bool { return p == nil },
	encode: func(p Procedure) ([]byte, error) {
		call, err := p.procedureCall()
		if err != nil {
			return nil, err
		}
		return marshal(call)
	},
	decode: func(*Connection, []byte) (Procedure, error) {
		return nil, encodingError("a call cannot be a result")
	},
}

// Invoke calls a procedure, and decodes its return value. The generated packages call it.
func Invoke[T any](ctx context.Context, conn *Connection, service, procedure string, codec Codec[T], args ...Argument) (T, error) {
	var zero T
	result, err := call(ctx, conn, service, procedure, args)
	if err != nil {
		return zero, err
	}
	if result.IsNull {
		if len(result.Value) > 0 {
			return zero, encodingError("a null result has a value")
		}
		if !codec.nullable {
			return zero, encodingError("null returned for a type that cannot hold null")
		}
		return zero, nil
	}
	return codec.Decode(conn, result.Value)
}

// InvokeVoid calls a procedure that returns no value. The generated packages call it.
func InvokeVoid(ctx context.Context, conn *Connection, service, procedure string, args ...Argument) error {
	_, err := call(ctx, conn, service, procedure, args)
	return err
}
