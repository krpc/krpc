package main

import (
	"cmp"
	"fmt"
	"reflect"
	"sync"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
	"github.com/krpc/krpc-go/internal/schema"
	"github.com/krpc/krpc-go/testservice"
	"google.golang.org/protobuf/proto"
)

// Conversions between conformance Values and the client's values, without the client's
// codecs, and the objects the testee holds by handle. Each object a call returns gets a new
// handle, so two handles can refer to one server object.

var handles = struct {
	sync.Mutex
	next    uint64
	objects map[uint64]krpc.Object
	// The connection an object made from an id belongs to
	conn *krpc.Connection
}{next: 1, objects: map[uint64]krpc.Object{}}

func addHandle(obj krpc.Object) uint64 {
	handles.Lock()
	defer handles.Unlock()
	handle := handles.next
	handles.next++
	handles.objects[handle] = obj
	return handle
}

func clearHandles() {
	handles.Lock()
	defer handles.Unlock()
	handles.objects = map[uint64]krpc.Object{}
}

func setDefaultConnection(conn *krpc.Connection) {
	handles.Lock()
	defer handles.Unlock()
	handles.conn = conn
}

func isNull(value *testee.Value) bool {
	_, ok := value.Value.(*testee.Value_Null)
	return ok
}

func isSkipped(value *testee.Value) bool {
	_, ok := value.Value.(*testee.Value_Skipped)
	return ok
}

// The number of arguments is between the procedure's required and total parameters
func argumentCount(procedure string, args []*testee.Value, required, total int) error {
	if len(args) < required || len(args) > total {
		return unsupported(fmt.Sprintf("the testee cannot call %s with %d arguments", procedure, len(args)))
	}
	return nil
}

// An argument for a required parameter, which Go has no way to skip
func required[T any](value *testee.Value, arg func(*testee.Value) (T, error)) (T, error) {
	if isSkipped(value) {
		var zero T
		return zero, unsupported("Go has no way to skip an argument with no default")
	}
	return arg(value)
}

// The value, which must not be null, as the Go type for it cannot hold null
func notNull(value *testee.Value) error {
	if isNull(value) {
		return unsupported("the Go type cannot hold null")
	}
	return nil
}

func scalarArg[T any](get func(*testee.Value) T) func(*testee.Value) (T, error) {
	return func(value *testee.Value) (T, error) {
		var zero T
		if err := notNull(value); err != nil {
			return zero, err
		}
		return get(value), nil
	}
}

var (
	argDouble = scalarArg((*testee.Value).GetDouble)
	argFloat  = scalarArg((*testee.Value).GetFloat)
	argSint32 = scalarArg((*testee.Value).GetSint32)
	argSint64 = scalarArg((*testee.Value).GetSint64)
	argUint32 = scalarArg((*testee.Value).GetUint32)
	argUint64 = scalarArg((*testee.Value).GetUint64)
	argBool   = scalarArg((*testee.Value).GetBool)
	argString = scalarArg((*testee.Value).GetString_)
	argBytes  = scalarArg(func(v *testee.Value) []byte {
		if v.GetBytes() == nil {
			return []byte{}
		}
		return v.GetBytes()
	})
)

func argNullable[T any](arg func(*testee.Value) (T, error)) func(*testee.Value) (*T, error) {
	return func(value *testee.Value) (*T, error) {
		if isNull(value) {
			return nil, nil
		}
		v, err := arg(value)
		if err != nil {
			return nil, err
		}
		return &v, nil
	}
}

// An object of any class, as the krpc.Object it holds. One made from an id is a
// TestService.TestClass, the class the tests make one of.
func argAnyObject(value *testee.Value) (krpc.Object, error) {
	if handle := value.GetObject().GetHandle(); handle != 0 {
		handles.Lock()
		defer handles.Unlock()
		return objectByHandle(handle)
	}
	x, err := argObject(testservice.TestClassCodec)(value)
	return x.Object, err
}

// The object the testee holds with a handle, with handles locked
func objectByHandle(handle uint64) (krpc.Object, error) {
	obj, ok := handles.objects[handle]
	if !ok {
		return krpc.Object{}, fmt.Errorf("no object with handle %d", handle)
	}
	return obj, nil
}

// An object of the class T. One the testee holds converts to T, as a program converts it,
// and one made from an id is decoded as the client decodes an object of the class.
func argObject[T krpc.RemoteObject](codec krpc.Codec[T]) func(*testee.Value) (T, error) {
	return func(value *testee.Value) (T, error) {
		var zero T
		if isNull(value) {
			return zero, nil
		}
		object := value.GetObject()
		if object == nil {
			return zero, fmt.Errorf("not an object: %v", value)
		}
		handles.Lock()
		defer handles.Unlock()
		// A handle of 0 asks for an object of the class with the given id
		if object.Handle == 0 {
			data, err := proto.Marshal(&schema.Object{Id: object.Id})
			if err != nil {
				return zero, err
			}
			return codec.Decode(handles.conn, data)
		}
		obj, err := objectByHandle(object.Handle)
		if err != nil {
			return zero, err
		}
		x, ok := krpc.As[T](obj)
		if !ok {
			return zero, fmt.Errorf("the object with handle %d is not a %T", object.Handle, zero)
		}
		return x, nil
	}
}

// The value of an enumeration, from its number, or from the member of its name in the
// enumeration's members, as the dispatch declares them
func argEnum[T ~int32](members map[string]T) func(*testee.Value) (T, error) {
	return func(value *testee.Value) (T, error) {
		if err := notNull(value); err != nil {
			return 0, err
		}
		enum := value.GetEnum()
		if enum.GetMember() == "" {
			return T(enum.GetValue()), nil
		}
		v, ok := members[enum.GetMember()]
		if !ok {
			return 0, fmt.Errorf("%s.%s has no member %s", enum.GetService(), enum.GetName(), enum.GetMember())
		}
		return v, nil
	}
}

func argList[T any](item func(*testee.Value) (T, error)) func(*testee.Value) ([]T, error) {
	return func(value *testee.Value) ([]T, error) {
		if err := notNull(value); err != nil {
			return nil, err
		}
		items := value.GetList().GetItems()
		v := make([]T, len(items))
		for i, x := range items {
			var err error
			if v[i], err = item(x); err != nil {
				return nil, err
			}
		}
		return v, nil
	}
}

func argSet[T comparable](item func(*testee.Value) (T, error)) func(*testee.Value) (map[T]struct{}, error) {
	return func(value *testee.Value) (map[T]struct{}, error) {
		if err := notNull(value); err != nil {
			return nil, err
		}
		v := map[T]struct{}{}
		for _, x := range value.GetSet().GetItems() {
			key, err := item(x)
			if err != nil {
				return nil, err
			}
			v[key] = struct{}{}
		}
		return v, nil
	}
}

func argDictionary[K comparable, V any](key func(*testee.Value) (K, error), item func(*testee.Value) (V, error)) func(*testee.Value) (map[K]V, error) {
	return func(value *testee.Value) (map[K]V, error) {
		if err := notNull(value); err != nil {
			return nil, err
		}
		v := map[K]V{}
		for _, entry := range value.GetDictionary().GetEntries() {
			k, err := key(entry.Key)
			if err != nil {
				return nil, err
			}
			if v[k], err = item(entry.Value); err != nil {
				return nil, err
			}
		}
		return v, nil
	}
}

// The items of a tuple or the fields of a struct, which must number n
func items(value *testee.Value, n int) ([]*testee.Value, error) {
	if err := notNull(value); err != nil {
		return nil, err
	}
	var items []*testee.Value
	switch v := value.Value.(type) {
	case *testee.Value_Tuple:
		items = v.Tuple.Items
	case *testee.Value_Struct:
		items = v.Struct.Fields
	default:
		return nil, fmt.Errorf("not a tuple or struct: %v", value)
	}
	if len(items) != n {
		return nil, unsupported(fmt.Sprintf("the Go type has %d items, where the value has %d", n, len(items)))
	}
	return items, nil
}

func argArray[A krpc.ArrayOf[T], T any](item func(*testee.Value) (T, error)) func(*testee.Value) (A, error) {
	return func(value *testee.Value) (x A, err error) {
		v, err := items(value, len(x))
		for i := 0; err == nil && i < len(x); i++ {
			x[i], err = item(v[i])
		}
		return x, err
	}
}

func argTuple2[A, B any](a func(*testee.Value) (A, error), b func(*testee.Value) (B, error)) func(*testee.Value) (krpc.Tuple2[A, B], error) {
	return func(value *testee.Value) (x krpc.Tuple2[A, B], err error) {
		v, err := items(value, 2)
		if err == nil {
			x.V0, err = a(v[0])
		}
		if err == nil {
			x.V1, err = b(v[1])
		}
		return x, err
	}
}

func argTuple3[A, B, C any](a func(*testee.Value) (A, error), b func(*testee.Value) (B, error), c func(*testee.Value) (C, error)) func(*testee.Value) (krpc.Tuple3[A, B, C], error) {
	return func(value *testee.Value) (x krpc.Tuple3[A, B, C], err error) {
		v, err := items(value, 3)
		if err == nil {
			x.V0, err = a(v[0])
		}
		if err == nil {
			x.V1, err = b(v[1])
		}
		if err == nil {
			x.V2, err = c(v[2])
		}
		return x, err
	}
}

func resultNone() *testee.Value { return &testee.Value{} }

func resultDouble(x float64) *testee.Value {
	return &testee.Value{Value: &testee.Value_Double{Double: x}}
}

func resultFloat(x float32) *testee.Value {
	return &testee.Value{Value: &testee.Value_Float{Float: x}}
}

func resultSint32(x int32) *testee.Value {
	return &testee.Value{Value: &testee.Value_Sint32{Sint32: x}}
}

func resultSint64(x int64) *testee.Value {
	return &testee.Value{Value: &testee.Value_Sint64{Sint64: x}}
}

func resultUint32(x uint32) *testee.Value {
	return &testee.Value{Value: &testee.Value_Uint32{Uint32: x}}
}

func resultUint64(x uint64) *testee.Value {
	return &testee.Value{Value: &testee.Value_Uint64{Uint64: x}}
}

func resultBool(x bool) *testee.Value {
	return &testee.Value{Value: &testee.Value_Bool{Bool: x}}
}

func resultString(x string) *testee.Value {
	return &testee.Value{Value: &testee.Value_String_{String_: x}}
}

func resultBytes(x []byte) *testee.Value {
	return &testee.Value{Value: &testee.Value_Bytes{Bytes: x}}
}

func resultNull() *testee.Value {
	return &testee.Value{Value: &testee.Value_Null{Null: true}}
}

func resultNullable[T any](result func(T) *testee.Value) func(*T) *testee.Value {
	return func(x *T) *testee.Value {
		if x == nil {
			return resultNull()
		}
		return result(*x)
	}
}

// An object, held by a new handle, with the class the client gave it
func resultObject[T krpc.RemoteObject](unwrap func(T) krpc.Object) func(T) *testee.Value {
	return func(x T) *testee.Value {
		obj := unwrap(x)
		if obj.IsNull() {
			return resultNull()
		}
		service, name := krpc.ClassOf(x)
		return &testee.Value{Value: &testee.Value_Object{Object: &testee.Object{
			Handle:  addHandle(obj),
			Id:      obj.ID(),
			Service: service,
			Name:    name,
		}}}
	}
}

func resultEnum[T ~int32](service, name string) func(T) *testee.Value {
	return func(x T) *testee.Value {
		return &testee.Value{Value: &testee.Value_Enum{Enum: &testee.Enum{
			Service: service, Name: name, Value: int32(x),
		}}}
	}
}

var (
	resultTestEnum = resultEnum[testservice.TestEnum]("TestService", "TestEnum")
	resultFlags    = resultEnum[testservice.TestFlags]("TestService", "TestFlags")
)

func resultList[T any](item func(T) *testee.Value) func([]T) *testee.Value {
	return func(x []T) *testee.Value {
		items := make([]*testee.Value, len(x))
		for i, v := range x {
			items[i] = item(v)
		}
		return &testee.Value{Value: &testee.Value_List{List: &testee.Items{Items: items}}}
	}
}

func resultSet[T comparable](item func(T) *testee.Value) func(map[T]struct{}) *testee.Value {
	return func(x map[T]struct{}) *testee.Value {
		items := []*testee.Value{}
		for v := range x {
			items = append(items, item(v))
		}
		return &testee.Value{Value: &testee.Value_Set{Set: &testee.Items{Items: items}}}
	}
}

func resultDictionary[K comparable, V any](key func(K) *testee.Value, item func(V) *testee.Value) func(map[K]V) *testee.Value {
	return func(x map[K]V) *testee.Value {
		entries := []*testee.Entry{}
		for k, v := range x {
			entries = append(entries, &testee.Entry{Key: key(k), Value: item(v)})
		}
		return &testee.Value{Value: &testee.Value_Dictionary{Dictionary: &testee.Entries{Entries: entries}}}
	}
}

func resultTuple(items ...*testee.Value) *testee.Value {
	return &testee.Value{Value: &testee.Value_Tuple{Tuple: &testee.Items{Items: items}}}
}

func resultArray[A krpc.ArrayOf[T], T any](item func(T) *testee.Value) func(A) *testee.Value {
	return func(x A) *testee.Value {
		values := make([]*testee.Value, len(x))
		for i := range values {
			values[i] = item(x[i])
		}
		return resultTuple(values...)
	}
}

func resultTuple2[A, B any](a func(A) *testee.Value, b func(B) *testee.Value) func(krpc.Tuple2[A, B]) *testee.Value {
	return func(x krpc.Tuple2[A, B]) *testee.Value { return resultTuple(a(x.V0), b(x.V1)) }
}

func resultTuple3[A, B, C any](a func(A) *testee.Value, b func(B) *testee.Value, c func(C) *testee.Value) func(krpc.Tuple3[A, B, C]) *testee.Value {
	return func(x krpc.Tuple3[A, B, C]) *testee.Value {
		return resultTuple(a(x.V0), b(x.V1), c(x.V2))
	}
}

func resultStruct(service, name string, fields ...*testee.Value) *testee.Value {
	return &testee.Value{Value: &testee.Value_Struct{Struct: &testee.Struct{
		Service: service, Name: name, Fields: fields,
	}}}
}

// The structures of the test service, by name, for a value with no static type
var structs = map[string]func(*testee.Value) (any, error){
	"TestStruct":         anyArg(argTestServiceTestStruct),
	"TestNullableStruct": anyArg(argTestServiceTestNullableStruct),
	"TestNestedStruct":   anyArg(argTestServiceTestNestedStruct),
	"TestFlagsStruct":    anyArg(argTestServiceTestFlagsStruct),
}

func anyArg[T any](arg func(*testee.Value) (T, error)) func(*testee.Value) (any, error) {
	return func(value *testee.Value) (any, error) { return arg(value) }
}

// A value as the Go value a call would give, for a value with no static type
func argAny(value *testee.Value) (any, error) {
	switch v := value.Value.(type) {
	case *testee.Value_Null:
		return nil, nil
	case *testee.Value_Object:
		return argAnyObject(value)
	case *testee.Value_Enum:
		if v.Enum.Name == "TestFlags" {
			return argEnum(membersTestServiceTestFlags)(value)
		}
		return argEnum(membersTestServiceTestEnum)(value)
	case *testee.Value_Struct:
		arg, ok := structs[v.Struct.Name]
		if !ok {
			return nil, unsupported("the testee has no struct " + v.Struct.Name)
		}
		return arg(value)
	case *testee.Value_Double:
		return v.Double, nil
	case *testee.Value_Sint32:
		return v.Sint32, nil
	case *testee.Value_String_:
		return v.String_, nil
	}
	return nil, unsupported(fmt.Sprintf("the testee cannot compare %v", value))
}

// Compares two values with a structure's Equal method, or with ==
func compare(a, b *testee.Value) (result *testee.Value, err error) {
	x, err := argAny(a)
	if err != nil {
		return nil, err
	}
	y, err := argAny(b)
	if err != nil {
		return nil, err
	}
	if equal := reflect.ValueOf(x).MethodByName("Equal"); equal.IsValid() && reflect.TypeOf(x) == reflect.TypeOf(y) {
		return resultBool(equal.Call([]reflect.Value{reflect.ValueOf(y)})[0].Bool()), nil
	}
	defer func() {
		if r := recover(); r != nil {
			result, err = nil, unsupported(fmt.Sprintf("Go has no == for the type: %v", r))
		}
	}()
	return resultBool(x == y), nil
}

// Orders two values with their Compare method, checking that their Equal method agrees
func order(a, b *testee.Value) (*testee.Value, error) {
	x, err := argAny(a)
	if err != nil {
		return nil, err
	}
	y, err := argAny(b)
	if err != nil {
		return nil, err
	}
	compare := reflect.ValueOf(x).MethodByName("Compare")
	if !compare.IsValid() || reflect.TypeOf(x) != reflect.TypeOf(y) {
		return nil, unsupported(fmt.Sprintf("Go has no order of %T and %T", x, y))
	}
	args := []reflect.Value{reflect.ValueOf(y)}
	result := cmp.Compare(compare.Call(args)[0].Int(), 0)
	if equal := reflect.ValueOf(x).MethodByName("Equal").Call(args)[0].Bool(); equal != (result == 0) {
		return nil, fmt.Errorf("Equal reports %t, and Compare orders the values %d", equal, result)
	}
	return resultSint32(int32(result)), nil
}

func flags(a, b *testee.Value) (testservice.TestFlags, testservice.TestFlags, error) {
	x, err := argEnum(membersTestServiceTestFlags)(a)
	if err != nil {
		return 0, 0, err
	}
	y, err := argEnum(membersTestServiceTestFlags)(b)
	return x, y, err
}
