package main

import (
	"context"
	"fmt"
	"strings"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
)

// A function value type the driver names, with the conversions of its arguments and values
type functionType struct {
	arg    func(*testee.Value) (any, error)
	run    func(context.Context, krpc.Expression, []any) (*testee.Value, error)
	stream func(context.Context, krpc.Expression) (streamHandle, error)
}

func typed[T any](arg func(*testee.Value) (T, error), result func(T) *testee.Value) functionType {
	return functionType{
		arg: anyArg(arg),
		run: func(ctx context.Context, function krpc.Expression, args []any) (*testee.Value, error) {
			v, err := krpc.Run[T](ctx, function, args...)
			if err != nil {
				return nil, err
			}
			return result(v), nil
		},
		stream: func(ctx context.Context, function krpc.Expression) (streamHandle, error) {
			s, err := krpc.AddFunctionStream[T](ctx, function)
			if err != nil {
				return nil, err
			}
			return streamOf(s, result), nil
		},
	}
}

var (
	argExpression    = argObject(krpc.ExpressionCodec)
	resultExpression = resultObject(func(x krpc.Expression) krpc.Object { return x.Object })
)

// The function types, by the names the driver gives them. The empty name is a function with
// no value.
var functionTypes = map[string]functionType{
	"":                         typed(func(*testee.Value) (struct{}, error) { return struct{}{}, nil }, resultVoid),
	"double":                   typed(argDouble, resultDouble),
	"float":                    typed(argFloat, resultFloat),
	"sint32":                   typed(argSint32, resultSint32),
	"sint64":                   typed(argSint64, resultSint64),
	"uint32":                   typed(argUint32, resultUint32),
	"uint64":                   typed(argUint64, resultUint64),
	"bool":                     typed(argBool, resultBool),
	"string":                   typed(argString, resultString),
	"bytes":                    typed(argBytes, resultBytes),
	"TestClass":                typed(argTestClass, resultTestClass),
	"TestEnum":                 typed(argEnum(membersTestServiceTestEnum), resultTestEnum),
	"TestFlags":                typed(argEnum(membersTestServiceTestFlags), resultFlags),
	"TestStruct":               typed(argTestServiceTestStruct, resultTestServiceTestStruct),
	"nullable sint32":          typed(argNullable(argSint32), resultNullable(resultSint32)),
	"list(sint32)":             typed(argList(argSint32), resultList(resultSint32)),
	"list(sint64)":             typed(argList(argSint64), resultList(resultSint64)),
	"list(nullable sint32)":    typed(argList(argNullable(argSint32)), resultList(resultNullable(resultSint32))),
	"list(string)":             typed(argList(argString), resultList(resultString)),
	"list(nullable TestClass)": typed(argList(argTestClass), resultList(resultTestClass)),
	"tuple(sint32)":            typed(argArray[[1]int32](argSint32), resultArray[[1]int32](resultSint32)),
	"set(sint32)":              typed(argSet(argSint32), resultSet(resultSint32)),
	"tuple(sint32,bool)":       typed(argTuple2(argSint32, argBool), resultTuple2(resultSint32, resultBool)),
	"dictionary(string,list(sint32))": typed(argDictionary(argString, argList(argSint32)),
		resultDictionary(resultString, resultList(resultSint32))),
	"dictionary(string,nullable TestClass)": typed(argDictionary(argString, argTestClass),
		resultDictionary(resultString, resultTestClass)),
	"tuple(sint32,nullable TestClass)": typed(argTuple2(argSint32, argTestClass),
		resultTuple2(resultSint32, resultTestClass)),
}

func functionTypeOf(name string) (functionType, error) {
	t, ok := functionTypes[name]
	if !ok {
		return functionType{}, unsupported("the testee has no function of type " + name)
	}
	return t, nil
}

// A null for a type named without "nullable", which the client's type holds, as an object's
// type does
func nullForNonNullable(name string, value *testee.Value) error {
	if isNull(value) && name != "" && !strings.HasPrefix(name, "nullable ") {
		return unsupported("the client's type can hold null")
	}
	return nil
}

// A stream of a function, whose type cannot be nullable
type functionStream struct {
	streamHandle
	name string
}

func (s functionStream) get(ctx context.Context) (*testee.Value, error) {
	v, err := s.streamHandle.get(ctx)
	if err != nil {
		return nil, err
	}
	return v, nullForNonNullable(s.name, v)
}

// The call of an invoke, built as for a stream
func procedureCall(ctx context.Context, conn *krpc.Connection, c *testee.Invoke) (krpc.Procedure, error) {
	s, err := dispatchOf(c)
	if err != nil {
		return nil, err
	}
	return s.call(ctx, conn, c.Procedure, c.Arguments, c.Bound)
}

func callTemplate(c *testee.Invoke) (krpc.CallTemplate, error) {
	s, err := serviceOf(c.Service)
	if err != nil {
		return krpc.CallTemplate{}, err
	}
	return s.callTemplate(c.Procedure)
}

// Runs a server side function command
func functionCommand(ctx context.Context, command *testee.Command, reply *testee.Reply) (*testee.Value, bool, error) {
	switch c := command.Command.(type) {
	case *testee.Command_Call:
		conn, err := connected(command)
		if err != nil {
			return nil, true, err
		}
		call, err := procedureCall(ctx, conn, c.Call.Invoke)
		if err != nil {
			return nil, true, err
		}
		function, err := krpc.ExpressionCall(ctx, conn, call)
		if err != nil {
			return nil, true, err
		}
		return resultExpression(function), true, nil
	case *testee.Command_CallWithArguments:
		conn, err := connected(command)
		if err != nil {
			return nil, true, err
		}
		var call krpc.Procedure
		if c.CallWithArguments.Template {
			call, err = callTemplate(c.CallWithArguments.Invoke)
		} else {
			call, err = procedureCall(ctx, conn, c.CallWithArguments.Invoke)
		}
		if err != nil {
			return nil, true, err
		}
		args := map[int32]krpc.Expression{}
		for position, value := range c.CallWithArguments.Arguments {
			if args[int32(position)], err = argExpression(value); err != nil {
				return nil, true, err
			}
		}
		function, err := krpc.ExpressionCallWithArguments(ctx, conn, call, args)
		if err != nil {
			return nil, true, err
		}
		return resultExpression(function), true, nil
	case *testee.Command_AddFunctionStream:
		t, err := functionTypeOf(c.AddFunctionStream.Type)
		if err != nil {
			return nil, true, err
		}
		function, err := argExpression(c.AddFunctionStream.Function)
		if err != nil {
			return nil, true, err
		}
		s, err := t.stream(ctx, function)
		if err != nil {
			return nil, true, err
		}
		reply.Result = &testee.Reply_Stream{Stream: addStreamHandle(functionStream{s, c.AddFunctionStream.Type})}
		return nil, true, nil
	case *testee.Command_CompileFunction:
		function, err := argExpression(c.CompileFunction.Function)
		if err != nil {
			return nil, true, err
		}
		return resultNone(), true, krpc.Compile(ctx, function)
	case *testee.Command_AddFunctionEvent:
		function, err := argExpression(c.AddFunctionEvent.Function)
		if err != nil {
			return nil, true, err
		}
		e, err := krpc.AddEvent(ctx, function)
		if err != nil {
			return nil, true, err
		}
		return resultEvent(e), true, nil
	case *testee.Command_RunFunction:
		v, err := runFunction(ctx, c.RunFunction)
		return v, true, err
	}
	return nil, false, nil
}

func runFunction(ctx context.Context, c *testee.RunFunction) (*testee.Value, error) {
	t, err := functionTypeOf(c.Type)
	if err != nil {
		return nil, err
	}
	function, err := argExpression(c.Function)
	if err != nil {
		return nil, err
	}
	args := make([]any, len(c.Arguments))
	for i, value := range c.Arguments {
		if i >= len(c.ArgumentTypes) {
			return nil, fmt.Errorf("argument %d has no type", i)
		}
		argType, err := functionTypeOf(c.ArgumentTypes[i])
		if err != nil {
			return nil, err
		}
		if args[i], err = argType.arg(value); err != nil {
			return nil, err
		}
	}
	v, err := t.run(ctx, function, args)
	if err != nil {
		return nil, err
	}
	return v, nullForNonNullable(c.Type, v)
}
