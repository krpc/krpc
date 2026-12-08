package krpc

import (
	"fmt"
	"reflect"
	"strings"
	"sync"

	"github.com/krpc/krpc-go/internal/schema"
)

// A codec of the values of one Go type, which a program names with a type parameter for the
// value of a server side function. It is built from the Go type and the kRPC type the server
// gives, and building it checks that the one describes the other.
type typeCodec struct {
	goType reflect.Type
	// The Codec[T] of goType the codec was erased from, if any, which a value of the type
	// decodes through directly
	typed    any
	nullable bool
	isNull   func(reflect.Value) bool
	encode   func(reflect.Value) ([]byte, error)
	decode   func(*Connection, []byte) (reflect.Value, error)
}

// The typeCodec of a Codec
func erase[T any](c Codec[T]) typeCodec {
	return typeCodec{
		goType:   reflect.TypeFor[T](),
		typed:    c,
		nullable: c.nullable,
		isNull: func(v reflect.Value) bool {
			x, _ := reflect.TypeAssert[T](v)
			return c.null(x)
		},
		encode: func(v reflect.Value) ([]byte, error) {
			x, _ := reflect.TypeAssert[T](v)
			return c.encode(x)
		},
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			v, err := c.decode(conn, data)
			return reflect.ValueOf(&v).Elem(), err
		},
	}
}

// The Codec of a typeCodec of the Go type T
func unerase[T any](c typeCodec) Codec[T] {
	if typed, ok := c.typed.(Codec[T]); ok {
		typed.nullable = c.nullable
		return typed
	}
	return Codec[T]{
		nullable: c.nullable,
		isNull:   func(v T) bool { return c.isNull(reflect.ValueOf(&v).Elem()) },
		encode:   func(v T) ([]byte, error) { return c.encode(reflect.ValueOf(&v).Elem()) },
		decode: func(conn *Connection, data []byte) (T, error) {
			var zero T
			v, err := c.decode(conn, data)
			if err != nil {
				return zero, err
			}
			return v.Interface().(T), nil
		},
	}
}

func (c typeCodec) encodeNested(v reflect.Value) ([]byte, error) {
	return encodeNested(c.nullable, c.isNull(v), func() ([]byte, error) { return c.encode(v) })
}

func (c typeCodec) decodeNested(conn *Connection, data []byte) (reflect.Value, error) {
	data, null, err := decodeNested(c.nullable, data)
	if err != nil || null {
		return reflect.Zero(c.goType), err
	}
	return c.decode(conn, data)
}

// The codecs of the value types, by type code
var scalarCodecs = map[schema.Type_TypeCode]typeCodec{
	schema.Type_DOUBLE: erase(Double),
	schema.Type_FLOAT:  erase(Float),
	schema.Type_SINT32: erase(Sint32),
	schema.Type_SINT64: erase(Sint64),
	schema.Type_UINT32: erase(Uint32),
	schema.Type_UINT64: erase(Uint64),
	schema.Type_BOOL:   erase(Bool),
	schema.Type_STRING: erase(String),
	schema.Type_BYTES:  erase(Bytes),
}

// A class, enumeration or structure of a service, which its package registers
type registeredType struct {
	code          schema.Type_TypeCode
	service, name string
	codec         typeCodec
	// The class of a class
	class *class
}

// The registered types, by Go type
var registry sync.Map

func register[T any](code schema.Type_TypeCode, service, name string, codec Codec[T]) {
	registry.Store(reflect.TypeFor[T](), registeredType{code, service, name, erase(codec), codec.class})
}

// Whether values of the type are values of the named kRPC type, which for an argument of a
// class type includes the objects of its derived classes
func (r registeredType) describes(typ *schema.Type, argument bool) bool {
	if r.service == typ.Service && r.name == typ.Name {
		return true
	}
	if !argument || r.class == nil {
		return false
	}
	for c := r.class.base; c != nil; c = c.base {
		if c.service == typ.Service && c.name == typ.Name {
			return true
		}
	}
	return false
}

var (
	emptyStruct = reflect.TypeFor[struct{}]()
	bytesType   = reflect.TypeFor[[]byte]()
	tuplePath   = reflect.TypeFor[Tuple2[int, int]]().PkgPath()
)

// The codec of the Go type for values of the kRPC type, and whether the Go type describes
// them. A nullable value inside a collection or structure is a pointer. The whole value of a
// function can be a pointer, or not, whether or not the function can give null. An object
// can always be null, as its Go type holds null. An argument of a class type can also be an
// object of a class derived from it.
func codecOf(t reflect.Type, typ *schema.Type, whole, argument bool) (typeCodec, bool) {
	class := typ.Code == schema.Type_CLASS
	if t.Kind() == reflect.Pointer && !class && (typ.Nullable || whole) {
		element, ok := codecOfValue(t.Elem(), typ, argument)
		if !ok {
			return typeCodec{}, false
		}
		return pointerCodec(t, element), true
	}
	if typ.Nullable && !class && !whole {
		return typeCodec{}, false
	}
	c, ok := codecOfValue(t, typ, argument)
	if class {
		c.nullable = typ.Nullable || whole
	}
	return c, ok
}

// The codec of the Go type for the non-null values of the kRPC type
func codecOfValue(t reflect.Type, typ *schema.Type, argument bool) (typeCodec, bool) {
	switch typ.Code {
	case schema.Type_CLASS, schema.Type_ENUMERATION, schema.Type_STRUCT:
		x, ok := registry.Load(t)
		if !ok {
			return typeCodec{}, false
		}
		r := x.(registeredType)
		if r.code != typ.Code || !r.describes(typ, argument) {
			return typeCodec{}, false
		}
		c := r.codec
		c.nullable = false
		return c, true
	case schema.Type_LIST:
		if t.Kind() != reflect.Slice || t == bytesType || len(typ.Types) != 1 {
			return typeCodec{}, false
		}
		item, ok := codecOf(t.Elem(), typ.Types[0], false, argument)
		if !ok {
			return typeCodec{}, false
		}
		return listCodec(t, item), true
	case schema.Type_SET:
		if t.Kind() != reflect.Map || t.Elem() != emptyStruct || len(typ.Types) != 1 {
			return typeCodec{}, false
		}
		item, ok := codecOf(t.Key(), typ.Types[0], false, argument)
		if !ok {
			return typeCodec{}, false
		}
		return setCodec(t, item), true
	case schema.Type_DICTIONARY:
		if t.Kind() != reflect.Map || t.Elem() == emptyStruct || len(typ.Types) != 2 {
			return typeCodec{}, false
		}
		key, ok := codecOf(t.Key(), typ.Types[0], false, argument)
		if !ok {
			return typeCodec{}, false
		}
		value, ok := codecOf(t.Elem(), typ.Types[1], false, argument)
		if !ok {
			return typeCodec{}, false
		}
		return dictionaryCodec(t, key, value), true
	case schema.Type_TUPLE:
		// An array, or a TupleN
		var item func(reflect.Value, int) reflect.Value
		var itemType func(int) reflect.Type
		switch {
		case t.Kind() == reflect.Array && t.Len() == len(typ.Types):
			item = reflect.Value.Index
			itemType = func(int) reflect.Type { return t.Elem() }
		case t.Kind() == reflect.Struct && t.PkgPath() == tuplePath &&
			strings.HasPrefix(t.Name(), "Tuple") && t.NumField() == len(typ.Types):
			item = reflect.Value.Field
			itemType = func(i int) reflect.Type { return t.Field(i).Type }
		default:
			return typeCodec{}, false
		}
		items := make([]typeCodec, len(typ.Types))
		for i, x := range typ.Types {
			var ok bool
			if items[i], ok = codecOf(itemType(i), x, false, argument); !ok {
				return typeCodec{}, false
			}
		}
		return tupleCodec(t, items, item), true
	}
	c, ok := scalarCodecs[typ.Code]
	return c, ok && c.goType == t
}

func pointerCodec(t reflect.Type, element typeCodec) typeCodec {
	return typeCodec{
		goType:   t,
		nullable: true,
		isNull:   func(v reflect.Value) bool { return v.IsNil() },
		encode:   func(v reflect.Value) ([]byte, error) { return element.encode(v.Elem()) },
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			x, err := element.decode(conn, data)
			if err != nil {
				return reflect.Zero(t), err
			}
			v := reflect.New(t.Elem())
			v.Elem().Set(x)
			return v, nil
		},
	}
}

func notNull(reflect.Value) bool { return false }

func listCodec(t reflect.Type, item typeCodec) typeCodec {
	return typeCodec{
		goType: t,
		isNull: notNull,
		encode: func(v reflect.Value) ([]byte, error) {
			items, err := encodeItems(item.encodeNested, func(yield func(reflect.Value) bool) {
				for i := range v.Len() {
					if !yield(v.Index(i)) {
						return
					}
				}
			}, v.Len())
			if err != nil {
				return nil, err
			}
			return marshal(&schema.List{Items: items})
		},
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			var list schema.List
			if err := unmarshal(data, &list); err != nil {
				return reflect.Zero(t), err
			}
			v := reflect.MakeSlice(t, len(list.Items), len(list.Items))
			for i, x := range list.Items {
				y, err := item.decodeNested(conn, x)
				if err != nil {
					return reflect.Zero(t), err
				}
				v.Index(i).Set(y)
			}
			return v, nil
		},
	}
}

func setCodec(t reflect.Type, item typeCodec) typeCodec {
	return typeCodec{
		goType: t,
		isNull: notNull,
		encode: func(v reflect.Value) ([]byte, error) {
			items, err := encodeItems(item.encodeNested, v.Seq(), v.Len())
			if err != nil {
				return nil, err
			}
			return marshal(&schema.Set{Items: items})
		},
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			var set schema.Set
			if err := unmarshal(data, &set); err != nil {
				return reflect.Zero(t), err
			}
			v := reflect.MakeMapWithSize(t, len(set.Items))
			for _, x := range set.Items {
				key, err := item.decodeNested(conn, x)
				if err != nil {
					return reflect.Zero(t), err
				}
				v.SetMapIndex(key, reflect.Zero(emptyStruct))
			}
			return v, nil
		},
	}
}

func dictionaryCodec(t reflect.Type, key, value typeCodec) typeCodec {
	return typeCodec{
		goType: t,
		isNull: notNull,
		encode: func(v reflect.Value) ([]byte, error) {
			return encodeEntries(key.encodeNested, value.encodeNested, v.Seq2(), v.Len())
		},
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			var dictionary schema.Dictionary
			if err := unmarshal(data, &dictionary); err != nil {
				return reflect.Zero(t), err
			}
			v := reflect.MakeMapWithSize(t, len(dictionary.Entries))
			for _, entry := range dictionary.Entries {
				k, err := key.decodeNested(conn, entry.Key)
				if err != nil {
					return reflect.Zero(t), err
				}
				x, err := value.decodeNested(conn, entry.Value)
				if err != nil {
					return reflect.Zero(t), err
				}
				v.SetMapIndex(k, x)
			}
			return v, nil
		},
	}
}

// The codec of a tuple, whose Go value gives its items through item
func tupleCodec(t reflect.Type, items []typeCodec, item func(reflect.Value, int) reflect.Value) typeCodec {
	return typeCodec{
		goType: t,
		isNull: notNull,
		encode: func(v reflect.Value) ([]byte, error) {
			tuple := &schema.Tuple{Items: make([][]byte, len(items))}
			for i, c := range items {
				var err error
				if tuple.Items[i], err = c.encodeNested(item(v, i)); err != nil {
					return nil, err
				}
			}
			return marshal(tuple)
		},
		decode: func(conn *Connection, data []byte) (reflect.Value, error) {
			fields, err := tupleItems(data, len(items))
			if err != nil {
				return reflect.Zero(t), err
			}
			v := reflect.New(t).Elem()
			for i, c := range items {
				x, err := c.decodeNested(conn, fields[i])
				if err != nil {
					return reflect.Zero(t), err
				}
				item(v, i).Set(x)
			}
			return v, nil
		},
	}
}

// The name of a kRPC type, as in "list(nullable sint32)"
func typeName(typ *schema.Type) string {
	name := strings.ToLower(typ.Code.String())
	switch typ.Code {
	case schema.Type_CLASS, schema.Type_ENUMERATION, schema.Type_STRUCT:
		name = typ.Service + "." + typ.Name
	case schema.Type_TUPLE, schema.Type_LIST, schema.Type_SET, schema.Type_DICTIONARY:
		items := make([]string, len(typ.Types))
		for i, x := range typ.Types {
			items[i] = typeName(x)
		}
		name = fmt.Sprintf("%s(%s)", name, strings.Join(items, ","))
	}
	if typ.Nullable {
		return "nullable " + name
	}
	return name
}
