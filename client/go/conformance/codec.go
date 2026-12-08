package main

import (
	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
	"github.com/krpc/krpc-go/testservice"
)

// The client's codec for each codec type the driver names, with the conversions of its values
type codecEntry struct {
	encode func(*testee.Value) ([]byte, error)
	decode func(*krpc.Connection, []byte) (*testee.Value, error)
}

func entry[T any](codec krpc.Codec[T], arg func(*testee.Value) (T, error), result func(T) *testee.Value) codecEntry {
	return codecEntry{
		encode: func(value *testee.Value) ([]byte, error) {
			v, err := arg(value)
			if err != nil {
				return nil, err
			}
			return codec.Encode(v)
		},
		decode: func(conn *krpc.Connection, data []byte) (*testee.Value, error) {
			v, err := codec.Decode(conn, data)
			if err != nil {
				return nil, err
			}
			return result(v), nil
		},
	}
}

var (
	testClass         = testservice.TestClassCodec
	nullableTestClass = krpc.NullableClass(testservice.TestClassCodec)
	argTestClass      = argObject(testservice.TestClassCodec)
	resultTestClass   = resultObject(func(x testservice.TestClass) krpc.Object { return x.Object })
)

var codecs = map[string]codecEntry{
	"double":       entry(krpc.Double, argDouble, resultDouble),
	"float":        entry(krpc.Float, argFloat, resultFloat),
	"sint32":       entry(krpc.Sint32, argSint32, resultSint32),
	"sint64":       entry(krpc.Sint64, argSint64, resultSint64),
	"uint32":       entry(krpc.Uint32, argUint32, resultUint32),
	"uint64":       entry(krpc.Uint64, argUint64, resultUint64),
	"bool":         entry(krpc.Bool, argBool, resultBool),
	"string":       entry(krpc.String, argString, resultString),
	"bytes":        entry(krpc.Bytes, argBytes, resultBytes),
	"TestEnum":     entry(testservice.TestEnumCodec, argEnum(membersTestServiceTestEnum), resultTestEnum),
	"TestClass":    entry(testClass, argTestClass, resultTestClass),
	"list(sint32)": entry(krpc.List(krpc.Sint32), argList(argSint32), resultList(resultSint32)),
	"set(sint32)":  entry(krpc.Set(krpc.Sint32), argSet(argSint32), resultSet(resultSint32)),
	"dictionary(string,sint32)": entry(krpc.Dictionary(krpc.String, krpc.Sint32),
		argDictionary(argString, argSint32), resultDictionary(resultString, resultSint32)),
	"tuple(sint32,bool)": entry(krpc.Tuple2Codec(krpc.Sint32, krpc.Bool),
		argTuple2(argSint32, argBool), resultTuple2(resultSint32, resultBool)),
	"list(list(nullable TestClass))": entry(krpc.List(krpc.List(nullableTestClass)),
		argList(argList(argTestClass)), resultList(resultList(resultTestClass))),
	"list(nullable sint32)": entry(krpc.List(krpc.Nullable(krpc.Sint32)),
		argList(argNullable(argSint32)), resultList(resultNullable(resultSint32))),
	"list(nullable bool)": entry(krpc.List(krpc.Nullable(krpc.Bool)),
		argList(argNullable(argBool)), resultList(resultNullable(resultBool))),
	"list(nullable bytes)": entry(krpc.List(krpc.Nullable(krpc.Bytes)),
		argList(argNullable(argBytes)), resultList(resultNullable(resultBytes))),
	"dictionary(string,nullable TestClass)": entry(krpc.Dictionary(krpc.String, nullableTestClass),
		argDictionary(argString, argTestClass), resultDictionary(resultString, resultTestClass)),
	"tuple(sint32,nullable TestClass)": entry(krpc.Tuple2Codec(krpc.Sint32, nullableTestClass),
		argTuple2(argSint32, argTestClass), resultTuple2(resultSint32, resultTestClass)),
	"list(nullable TestClass)": entry(krpc.List(nullableTestClass),
		argList(argTestClass), resultList(resultTestClass)),
	"tuple(uint32)": entry(krpc.Array[[1]uint32](krpc.Uint32),
		argArray[[1]uint32](argUint32), resultArray[[1]uint32](resultUint32)),
	"tuple(uint32,string,bool)": entry(krpc.Tuple3Codec(krpc.Uint32, krpc.String, krpc.Bool),
		argTuple3(argUint32, argString, argBool), resultTuple3(resultUint32, resultString, resultBool)),
	"tuple(sint32,sint64)": entry(krpc.Tuple2Codec(krpc.Sint32, krpc.Sint64),
		argTuple2(argSint32, argSint64), resultTuple2(resultSint32, resultSint64)),
	"tuple(sint32,nullable string)": entry(krpc.Tuple2Codec(krpc.Sint32, krpc.Nullable(krpc.String)),
		argTuple2(argSint32, argNullable(argString)), resultTuple2(resultSint32, resultNullable(resultString))),
	"dictionary(string,list(uint32))": entry(krpc.Dictionary(krpc.String, krpc.List(krpc.Uint32)),
		argDictionary(argString, argList(argUint32)), resultDictionary(resultString, resultList(resultUint32))),
	"dictionary(string,nullable sint32)": entry(krpc.Dictionary(krpc.String, krpc.Nullable(krpc.Sint32)),
		argDictionary(argString, argNullable(argSint32)), resultDictionary(resultString, resultNullable(resultSint32))),
	"list(nullable list(uint32))": entry(krpc.List(krpc.Nullable(krpc.List(krpc.Uint32))),
		argList(argNullable(argList(argUint32))), resultList(resultNullable(resultList(resultUint32)))),
	"list(nullable TestStruct)": entry(krpc.List(krpc.Nullable(testservice.TestStructCodec)),
		argList(argNullable(argTestServiceTestStruct)), resultList(resultNullable(resultTestServiceTestStruct))),
	"list(string)": entry(krpc.List(krpc.String), argList(argString), resultList(resultString)),
	"TestStruct": entry(testservice.TestStructCodec,
		argTestServiceTestStruct, resultTestServiceTestStruct),
	"TestNullableStruct": entry(testservice.TestNullableStructCodec,
		argTestServiceTestNullableStruct, resultTestServiceTestNullableStruct),
}

func encode(command *testee.Encode) (*testee.Value, error) {
	e, ok := codecs[command.Type]
	if !ok {
		return nil, unsupported("the testee has no codec type " + command.Type)
	}
	data, err := e.encode(command.Value)
	if err != nil {
		return nil, err
	}
	return resultBytes(data), nil
}

func decode(conn *krpc.Connection, command *testee.Decode) (*testee.Value, error) {
	e, ok := codecs[command.Type]
	if !ok {
		return nil, unsupported("the testee has no codec type " + command.Type)
	}
	return e.decode(conn, command.Data)
}
