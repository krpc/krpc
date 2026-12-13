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

// Procedure is a call that a member of the KRPC service takes, such as
// KRPC.Expression.Call: a [Call], or a [CallTemplate].
type Procedure interface {
	procedureCall() (*schema.ProcedureCall, error)
}

// CallTemplate is the call template of a procedure: a call that names the procedure and
// carries no arguments, for KRPC.Expression.CallWithArguments to supply each one. The
// CallTemplate form of each member returns one, such as
// spacecenter.FlightMeanAltitudeCallTemplate().
type CallTemplate struct {
	service, procedure string
}

// NewCallTemplate builds the call template of a procedure. The generated packages call it.
func NewCallTemplate(service, procedure string) CallTemplate {
	return CallTemplate{service: service, procedure: procedure}
}

func (t CallTemplate) procedureCall() (*schema.ProcedureCall, error) {
	return &schema.ProcedureCall{Service: t.service, Procedure: t.procedure}, nil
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
	return invoke(ctx, conn, service, procedure, codec, nil, args)
}

// Calls a procedure, and decodes its return value. addsStream, when not nil, runs on the
// reading goroutine with the id of the stream the call adds.
func invoke[T any](ctx context.Context, conn *Connection, service, procedure string, codec Codec[T], addsStream func(id uint64), args []Argument) (T, error) {
	var zero T
	call, err := procedureCall(service, procedure, args)
	if err != nil {
		return zero, err
	}
	result, err := conn.invoke(ctx, call, addsStream)
	if err != nil {
		return zero, err
	}
	return decodeResult(conn, codec, result)
}

// The value of a call's result, or the error it carries
func decodeResult[T any](conn *Connection, codec Codec[T], result *schema.ProcedureResult) (T, error) {
	var zero T
	if result.Error != nil {
		return zero, serverError(result.Error)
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
	_, err := Invoke(ctx, conn, service, procedure, noneCodec, args...)
	return err
}
