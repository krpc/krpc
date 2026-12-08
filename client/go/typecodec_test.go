package krpc

import (
	"reflect"
	"testing"

	"github.com/krpc/krpc-go/internal/schema"
)

func scalarType(code schema.Type_TypeCode, nullable bool) *schema.Type {
	return &schema.Type{Code: code, Nullable: nullable}
}

func collectionType(code schema.Type_TypeCode, items ...*schema.Type) *schema.Type {
	return &schema.Type{Code: code, Types: items}
}

func TestCodecOfDescribes(t *testing.T) {
	sint32 := scalarType(schema.Type_SINT32, false)
	nullableSint32 := scalarType(schema.Type_SINT32, true)
	cases := []struct {
		goType    reflect.Type
		typ       *schema.Type
		whole     bool
		describes bool
	}{
		{reflect.TypeFor[int32](), sint32, true, true},
		{reflect.TypeFor[int64](), sint32, true, false},
		// The whole value can be a pointer, or not, whatever its nullability
		{reflect.TypeFor[*int32](), sint32, true, true},
		{reflect.TypeFor[int32](), nullableSint32, true, true},
		// An item is a pointer exactly when it can be null
		{reflect.TypeFor[[]*int32](), collectionType(schema.Type_LIST, nullableSint32), true, true},
		{reflect.TypeFor[[]int32](), collectionType(schema.Type_LIST, nullableSint32), true, false},
		{reflect.TypeFor[[]*int32](), collectionType(schema.Type_LIST, sint32), true, false},
		{reflect.TypeFor[[]int32](), collectionType(schema.Type_SET, sint32), true, false},
		{reflect.TypeFor[map[int32]struct{}](), collectionType(schema.Type_SET, sint32), true, true},
		{reflect.TypeFor[[]byte](), collectionType(schema.Type_LIST, scalarType(schema.Type_UINT32, false)), true, false},
		{reflect.TypeFor[Tuple2[int32, bool]](),
			collectionType(schema.Type_TUPLE, sint32, scalarType(schema.Type_BOOL, false)), true, true},
		{reflect.TypeFor[[2]int32](),
			collectionType(schema.Type_TUPLE, sint32, scalarType(schema.Type_BOOL, false)), true, false},
		{reflect.TypeFor[[2]int32](), collectionType(schema.Type_TUPLE, sint32, sint32), true, true},
		{reflect.TypeFor[[1]int32](), collectionType(schema.Type_TUPLE, sint32, sint32), true, false},
	}
	for _, c := range cases {
		if _, ok := codecOf(c.goType, c.typ, c.whole, false); ok != c.describes {
			t.Errorf("%v for %s: describes is %v", c.goType, typeName(c.typ), ok)
		}
	}
}

func TestTypeCodecRoundTrip(t *testing.T) {
	typ := collectionType(schema.Type_DICTIONARY, scalarType(schema.Type_STRING, false),
		collectionType(schema.Type_LIST, scalarType(schema.Type_SINT32, true)))
	c, ok := codecOf(reflect.TypeFor[map[string][]*int32](), typ, true, false)
	if !ok {
		t.Fatal("the Go type does not describe the dictionary")
	}
	codec := unerase[map[string][]*int32](c)
	five := int32(5)
	value := map[string][]*int32{"a": {&five, nil}}
	data, err := codec.Encode(value)
	if err != nil {
		t.Fatal(err)
	}
	// The generic codecs encode the same value the same way
	expected, _ := Dictionary(String, List(Nullable(Sint32))).Encode(value)
	if string(data) != string(expected) {
		t.Errorf("encoded %x, where the generic codec gives %x", data, expected)
	}
	decoded, err := codec.Decode(nil, data)
	if err != nil {
		t.Fatal(err)
	}
	if items := decoded["a"]; len(items) != 2 || *items[0] != 5 || items[1] != nil {
		t.Errorf("decoded %v", decoded)
	}
}

func TestDerivedClassArgument(t *testing.T) {
	shapeType := &schema.Type{Code: schema.Type_CLASS, Service: "Test", Name: "Shape"}
	circleType := &schema.Type{Code: schema.Type_CLASS, Service: "Test", Name: "Circle"}
	if _, ok := codecOf(reflect.TypeFor[circle](), shapeType, true, true); !ok {
		t.Error("a Circle does not pass to a parameter of type Shape")
	}
	if _, ok := codecOf(reflect.TypeFor[circle](), shapeType, true, false); ok {
		t.Error("a Shape value decodes as a Circle")
	}
	if _, ok := codecOf(reflect.TypeFor[shape](), circleType, true, true); ok {
		t.Error("a Shape passes to a parameter of type Circle")
	}
}
