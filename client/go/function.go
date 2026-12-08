package krpc

import (
	"context"
	"fmt"
	"math/big"
	"reflect"
	"sync"

	"github.com/krpc/krpc-go/internal/schema"
)

// The types of a server side function's value and parameters, as the server gives them
type functionTypes struct {
	// The type of the value, or nil for a function with no value
	value      *schema.Type
	parameters []*schema.Type
	// The Codec[T] of the value as each Go type T, by reflect.Type
	codecs sync.Map
}

// The types of a function, from the server the first time and then from the connection's
// cache
func (c *Connection) functionTypes(ctx context.Context, function Expression) (*functionTypes, error) {
	if c == nil {
		return nil, errNoConnection()
	}
	id := function.Object.ID()
	c.mu.Lock()
	types, ok := c.functions[id]
	c.mu.Unlock()
	if ok {
		return types, nil
	}
	types = &functionTypes{}
	hasValue, err := function.HasReturnType(ctx)
	if err != nil {
		return nil, err
	}
	if hasValue {
		value, err := function.ReturnType(ctx)
		if err != nil {
			return nil, err
		}
		if types.value, err = remoteType(ctx, value); err != nil {
			return nil, err
		}
	}
	parameters, err := function.ParameterTypes(ctx)
	if err != nil {
		return nil, err
	}
	for _, x := range parameters {
		typ, err := remoteType(ctx, x)
		if err != nil {
			return nil, err
		}
		types.parameters = append(types.parameters, typ)
	}
	c.mu.Lock()
	c.functions[id] = types
	c.mu.Unlock()
	return types, nil
}

// The type message of a KRPC.Type object
func remoteType(ctx context.Context, t Type) (*schema.Type, error) {
	code, err := t.Code(ctx)
	if err != nil {
		return nil, err
	}
	typ := &schema.Type{Code: schema.Type_TypeCode(code)}
	if typ.Nullable, err = t.Nullable(ctx); err != nil {
		return nil, err
	}
	switch typ.Code {
	case schema.Type_CLASS, schema.Type_ENUMERATION, schema.Type_STRUCT:
		if typ.Service, err = t.Service(ctx); err != nil {
			return nil, err
		}
		if typ.Name, err = t.Name(ctx); err != nil {
			return nil, err
		}
	case schema.Type_TUPLE, schema.Type_LIST, schema.Type_SET, schema.Type_DICTIONARY:
		items, err := t.Types(ctx)
		if err != nil {
			return nil, err
		}
		for _, x := range items {
			item, err := remoteType(ctx, x)
			if err != nil {
				return nil, err
			}
			typ.Types = append(typ.Types, item)
		}
	}
	return typ, nil
}

// The codec of a function's value as the Go type T. struct{} is the type of a function with
// no value.
func valueCodec[T any](types *functionTypes) (Codec[T], error) {
	t := reflect.TypeFor[T]()
	if x, ok := types.codecs.Load(t); ok {
		return x.(Codec[T]), nil
	}
	var codec Codec[T]
	if types.value == nil {
		if t != emptyStruct {
			return Codec[T]{}, usageError(
				"the function has no value, so its type parameter is struct{}, not %v", t)
		}
		codec = any(noneCodec).(Codec[T])
	} else {
		c, ok := codecOf(t, types.value, true, false)
		if !ok {
			return Codec[T]{}, usageError(
				"the function's value is %s, which %v does not describe", typeName(types.value), t)
		}
		codec = unerase[T](c)
	}
	types.codecs.Store(t, codec)
	return codec, nil
}

func noParameters(types *functionTypes) error {
	if len(types.parameters) > 0 {
		return usageError(
			"the function has %d parameters, and only a run passes arguments", len(types.parameters))
	}
	return nil
}

// Run runs a server side function in one game update, or several for a function that waits,
// and returns its value as the Go type T, with struct{} for a function with no value. The
// arguments are passed to the function's parameters in order. A Go number converts to the
// number type of its parameter, when the parameter's type holds it. Returns a *UsageError
// when T does not describe the function's value, or when the arguments do not match the
// parameters.
func Run[T any](ctx context.Context, function Expression, args ...any) (T, error) {
	var zero T
	conn := function.Object.Connection()
	types, err := conn.functionTypes(ctx, function)
	if err != nil {
		return zero, err
	}
	codec, err := valueCodec[T](types)
	if err != nil {
		return zero, err
	}
	if len(args) != len(types.parameters) {
		return zero, usageError(
			"the function takes %d arguments, where %d are given", len(types.parameters), len(args))
	}
	encoded := make([]*[]byte, len(args))
	for i, arg := range args {
		if encoded[i], err = encodeArgument(i, arg, types.parameters[i]); err != nil {
			return zero, err
		}
	}
	// The value comes encoded in a bytes value
	data, err := Invoke(ctx, conn, "KRPC", "RunFunction", nullableBytes,
		Arg(0, ExpressionCodec, function), Arg(1, argumentsCodec, encoded))
	if err != nil || types.value == nil {
		return zero, err
	}
	if data == nil {
		return decodeResult(conn, codec, &schema.ProcedureResult{IsNull: true})
	}
	return decodeResult(conn, codec, &schema.ProcedureResult{Value: *data})
}

// The codecs of the encoded arguments and value of a run
var (
	nullableBytes  = Nullable(Bytes)
	argumentsCodec = List(nullableBytes)
)

// The encoding of an argument of a run at its parameter's type, or nil for a null
func encodeArgument(position int, arg any, typ *schema.Type) (*[]byte, error) {
	argError := func(message string, a ...any) error {
		return usageError("argument %d %s", position+1, fmt.Sprintf(message, a...))
	}
	null := func() (*[]byte, error) {
		if !typ.Nullable {
			return nil, argError("is null, and its parameter, of type %s, cannot be null", typeName(typ))
		}
		return nil, nil
	}
	if arg == nil {
		return null()
	}
	v := reflect.ValueOf(arg)
	v, err := convertNumber(v, typ.Code)
	if err != nil {
		return nil, argError("%v", err)
	}
	c, ok := codecOf(v.Type(), typ, true, true)
	if !ok {
		return nil, argError("is a %v, which cannot pass to a parameter of type %s", v.Type(), typeName(typ))
	}
	if c.isNull(v) {
		return null()
	}
	data, err := c.encode(v)
	if err != nil {
		return nil, argError("%v", err)
	}
	return &data, nil
}

// A Go number converted to the number type of a parameter. An integer converts to any number
// type that holds it exactly, and a floating point number to a floating point type whose range
// holds it. A value of a named type, such as an enumeration, is left as it is.
func convertNumber(v reflect.Value, code schema.Type_TypeCode) (reflect.Value, error) {
	target := scalarCodecs[code].goType
	if target == nil || v.Type().PkgPath() != "" || v.Type() == target {
		return v, nil
	}
	switch target.Kind() {
	case reflect.Float32, reflect.Float64, reflect.Int32, reflect.Int64, reflect.Uint32, reflect.Uint64:
	default:
		return v, nil
	}
	x := reflect.New(target).Elem()
	switch {
	case v.CanInt():
		n := v.Int()
		switch {
		case x.CanInt() && !x.OverflowInt(n):
			x.SetInt(n)
		case x.CanUint() && n >= 0 && !x.OverflowUint(uint64(n)):
			x.SetUint(uint64(n))
		case x.CanFloat() && exactInt(x, float64(n), new(big.Float).SetInt64(n)):
			x.SetFloat(float64(n))
		default:
			return v, fmt.Errorf("is %d, out of the range of a %v", n, target)
		}
	case v.CanUint():
		n := v.Uint()
		switch {
		case x.CanInt() && n <= 1<<63-1 && !x.OverflowInt(int64(n)):
			x.SetInt(int64(n))
		case x.CanUint() && !x.OverflowUint(n):
			x.SetUint(n)
		case x.CanFloat() && exactInt(x, float64(n), new(big.Float).SetUint64(n)):
			x.SetFloat(float64(n))
		default:
			return v, fmt.Errorf("is %d, out of the range of a %v", n, target)
		}
	case v.CanFloat() && x.CanFloat():
		if x.OverflowFloat(v.Float()) {
			return v, fmt.Errorf("is %v, out of the range of a %v", v.Float(), target)
		}
		x.SetFloat(v.Float())
	default:
		return v, nil
	}
	return x, nil
}

// Whether a floating point value of the type of x holds an integer exactly
func exactInt(x reflect.Value, f float64, n *big.Float) bool {
	if x.Kind() == reflect.Float32 {
		f = float64(float32(f))
	}
	return big.NewFloat(f).Cmp(n) == 0
}

// AddFunctionStream adds a stream of a server side function's value, as the Go type T. A
// stream of a function with no value, of type struct{}, runs the function on each update for
// its effects. Returns a *UsageError when T does not describe the function's value, or
// when the function has parameters.
func AddFunctionStream[T any](ctx context.Context, function Expression) (*Stream[T], error) {
	conn := function.Object.Connection()
	types, err := conn.functionTypes(ctx, function)
	if err != nil {
		return nil, err
	}
	if err := noParameters(types); err != nil {
		return nil, err
	}
	codec, err := valueCodec[T](types)
	if err != nil {
		return nil, err
	}
	s := newStreamState(conn, codec)
	if err := addStream(ctx, conn, s, "KRPC", "AddFunctionStream", Arg(0, ExpressionCodec, function)); err != nil {
		return nil, err
	}
	return &Stream[T]{state: s}, nil
}

// AddEvent adds an event that fires each time a server side function's bool value becomes
// true. Returns a *UsageError when the function has parameters. The server checks that
// the value is a bool.
func AddEvent(ctx context.Context, function Expression) (*Event, error) {
	conn := function.Object.Connection()
	types, err := conn.functionTypes(ctx, function)
	if err != nil {
		return nil, err
	}
	if err := noParameters(types); err != nil {
		return nil, err
	}
	return InvokeEvent(ctx, conn, "KRPC", "AddEvent", Arg(0, ExpressionCodec, function))
}

// Compile compiles a server side function, so that its first run is as fast as the runs after
// it.
func Compile(ctx context.Context, function Expression) error {
	return InvokeVoid(ctx, function.Object.Connection(), "KRPC", "CompileFunction",
		Arg(0, ExpressionCodec, function))
}
