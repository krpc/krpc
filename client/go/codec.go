package krpc

import (
	"maps"
	"math"
	"slices"
	"unicode/utf8"

	"github.com/krpc/krpc-go/internal/schema"
	"google.golang.org/protobuf/encoding/protowire"
	"google.golang.org/protobuf/proto"
)

// Codec encodes and decodes the values of one kRPC type as the Go type T. The generated
// packages build a codec for each type they use, from the codecs of this package.
type Codec[T any] struct {
	// Whether the type can hold null, and whether a value is null
	nullable bool
	isNull   func(T) bool
	encode   func(T) ([]byte, error)
	decode   func(*Connection, []byte) (T, error)
	// The class of a class's codec, which its objects are declared as
	class *class
	// The fields of a structure's codec, which SetFields fills in
	fields *[]StructField[T]
}

// Encode encodes a value, as an argument of a call carries it. A null argument has no
// encoding, as the argument carries a flag in its place, so Encode fails on null.
func (c Codec[T]) Encode(value T) ([]byte, error) {
	if c.null(value) {
		if c.nullable {
			return nil, usageError("null has no encoding of its own, only a flag of the argument")
		}
		return nil, usageError(nullMessage)
	}
	return c.encode(value)
}

// Decode decodes a value, as the result of a call carries it. The connection is the one
// the objects in the value belong to.
func (c Codec[T]) Decode(conn *Connection, data []byte) (T, error) {
	return c.decode(conn, data)
}

// The value is null, in a type that can hold null or one whose zero value stands for null
func (c Codec[T]) null(value T) bool {
	return c.isNull != nil && c.isNull(value)
}

// The encoding of a value inside a collection or structure
func (c Codec[T]) encodeNested(value T) ([]byte, error) {
	return encodeNested(c.nullable, c.null(value), func() ([]byte, error) { return c.encode(value) })
}

func (c Codec[T]) decodeNested(conn *Connection, data []byte) (T, error) {
	var zero T
	data, null, err := decodeNested(c.nullable, data)
	if err != nil || null {
		return zero, err
	}
	return c.decode(conn, data)
}

// The encoding of a value inside a collection or structure, which carries a presence bool
// before a value of a type that can hold null
func encodeNested(nullable, null bool, encode func() ([]byte, error)) ([]byte, error) {
	if null {
		if !nullable {
			return nil, usageError(nullMessage)
		}
		return []byte{0}, nil
	}
	data, err := encode()
	if err != nil {
		return nil, err
	}
	if nullable {
		return append([]byte{1}, data...), nil
	}
	return data, nil
}

// The encoding of a value inside a collection or structure, without its presence bool, and
// whether the value is null
func decodeNested(nullable bool, data []byte) ([]byte, bool, error) {
	if !nullable {
		return data, false, nil
	}
	if len(data) == 0 {
		return nil, false, encodingError("a nullable value has no presence bool")
	}
	switch data[0] {
	case 0:
		if len(data) != 1 {
			return nil, false, encodingError("a null value has bytes after its presence bool")
		}
		return nil, true, nil
	case 1:
		return data[1:], false, nil
	}
	return nil, false, encodingError("a presence bool is not 0 or 1")
}

func scalar[T any](encode func(T) []byte, decode func([]byte) (T, error)) Codec[T] {
	return Codec[T]{
		encode: func(v T) ([]byte, error) { return encode(v), nil },
		decode: func(_ *Connection, data []byte) (T, error) { return decode(data) },
	}
}

// The varint that fills data
func varint(data []byte) (uint64, error) {
	v, n := protowire.ConsumeVarint(data)
	if n < 0 {
		return 0, encodingError("malformed varint")
	}
	if n != len(data) {
		return 0, encodingError("bytes left over after a value")
	}
	return v, nil
}

// The length prefixed bytes that fill data
func lengthPrefixed(data []byte) ([]byte, error) {
	v, n := protowire.ConsumeBytes(data)
	if n < 0 {
		return nil, encodingError("malformed length prefixed value")
	}
	if n != len(data) {
		return nil, encodingError("bytes left over after a value")
	}
	return v, nil
}

func sint32(v uint64) (int32, error) {
	x := protowire.DecodeZigZag(v)
	if x < math.MinInt32 || x > math.MaxInt32 {
		return 0, encodingError("a sint32 value is out of range")
	}
	return int32(x), nil
}

// The codecs of the value types.
var (
	Double = scalar(
		func(v float64) []byte { return protowire.AppendFixed64(nil, math.Float64bits(v)) },
		func(data []byte) (float64, error) {
			if len(data) != 8 {
				return 0, encodingError("a double is not 8 bytes")
			}
			v, _ := protowire.ConsumeFixed64(data)
			return math.Float64frombits(v), nil
		})
	Float = scalar(
		func(v float32) []byte { return protowire.AppendFixed32(nil, math.Float32bits(v)) },
		func(data []byte) (float32, error) {
			if len(data) != 4 {
				return 0, encodingError("a float is not 4 bytes")
			}
			v, _ := protowire.ConsumeFixed32(data)
			return math.Float32frombits(v), nil
		})
	Sint32 = scalar(
		func(v int32) []byte { return protowire.AppendVarint(nil, protowire.EncodeZigZag(int64(v))) },
		func(data []byte) (int32, error) {
			v, err := varint(data)
			if err != nil {
				return 0, err
			}
			return sint32(v)
		})
	Sint64 = scalar(
		func(v int64) []byte { return protowire.AppendVarint(nil, protowire.EncodeZigZag(v)) },
		func(data []byte) (int64, error) {
			v, err := varint(data)
			return protowire.DecodeZigZag(v), err
		})
	Uint32 = scalar(
		func(v uint32) []byte { return protowire.AppendVarint(nil, uint64(v)) },
		func(data []byte) (uint32, error) {
			v, err := varint(data)
			if err == nil && v > math.MaxUint32 {
				err = encodingError("a uint32 value is out of range")
			}
			return uint32(v), err
		})
	Uint64 = scalar(
		func(v uint64) []byte { return protowire.AppendVarint(nil, v) },
		varint)
	Bool = scalar(
		func(v bool) []byte { return protowire.AppendVarint(nil, protowire.EncodeBool(v)) },
		func(data []byte) (bool, error) {
			v, err := varint(data)
			if err == nil && v > 1 {
				err = encodingError("a bool value is not 0 or 1")
			}
			return v == 1, err
		})
	String = scalar(
		func(v string) []byte { return protowire.AppendString(nil, v) },
		func(data []byte) (string, error) {
			v, err := lengthPrefixed(data)
			if err == nil && !utf8.Valid(v) {
				err = encodingError("a string is not valid UTF-8")
			}
			return string(v), err
		})
	Bytes = scalar(
		func(v []byte) []byte { return protowire.AppendBytes(nil, v) },
		func(data []byte) ([]byte, error) {
			v, err := lengthPrefixed(data)
			if err != nil {
				return nil, err
			}
			return append([]byte{}, v...), nil
		})
)

// Nullable is the codec of a type that can hold null, as a pointer that is nil for null.
func Nullable[T any](c Codec[T]) Codec[*T] {
	return Codec[*T]{
		nullable: true,
		isNull:   func(v *T) bool { return v == nil },
		encode:   func(v *T) ([]byte, error) { return c.encode(*v) },
		decode: func(conn *Connection, data []byte) (*T, error) {
			v, err := c.decode(conn, data)
			if err != nil {
				return nil, err
			}
			return &v, nil
		},
	}
}

// Enum is the codec of a service's enumeration, with the given values. Decoding a value it
// does not declare fails.
func Enum[T ~int32](service, name string, values ...T) Codec[T] {
	declared := make(map[T]bool, len(values))
	for _, x := range values {
		declared[x] = true
	}
	c := enumCodec(func(v T) bool { return declared[v] })
	register(schema.Type_ENUMERATION, service, name, c)
	return c
}

// Flags is the codec of a service's flags enumeration, whose values combine the flags in the
// mask. Decoding a value with a bit outside the mask fails.
func Flags[T ~int32](service, name string, mask T) Codec[T] {
	c := enumCodec(func(v T) bool { return v&^mask == 0 })
	register(schema.Type_ENUMERATION, service, name, c)
	return c
}

func enumCodec[T ~int32](declared func(T) bool) Codec[T] {
	return Codec[T]{
		encode: func(v T) ([]byte, error) { return Sint32.encode(int32(v)) },
		decode: func(conn *Connection, data []byte) (T, error) {
			x, err := Sint32.decode(conn, data)
			v := T(x)
			if err == nil && !declared(v) {
				err = encodingError("%d is not a value of the enumeration", x)
			}
			return v, err
		},
	}
}

// Class is the codec of a class, whose values are objects, given the class's service, name
// and ids, the codec of its base class or nil, and the function that puts an object in a
// value of the class. It registers the class, so that an object returned as a base class
// takes it as its own class, and a server side function can return its objects. The
// generated packages call it as they initialize.
//
// The zero value of the class is null, which the codec cannot encode. An object is an Object
// message, which a client sends with the id alone.
func Class[T interface {
	comparable
	RemoteObject
}](service, name string, serviceID, classID uint32, base ClassCodec, wrap func(Object) T) Codec[T] {
	var zero T
	declared := &class{service: service, name: name, wrap: func(o Object) any { return wrap(o) }}
	if base != nil {
		declared.base = base.classOf()
	}
	c := Codec[T]{
		isNull: func(v T) bool { return v == zero },
		encode: func(v T) ([]byte, error) { return marshal(&schema.Object{Id: v.object().id}) },
		decode: func(conn *Connection, data []byte) (T, error) {
			var message schema.Object
			if err := unmarshal(data, &message); err != nil {
				return zero, err
			}
			own, err := declared.ownClass(message.ServiceId, message.ClassId)
			if err != nil {
				return zero, err
			}
			return wrap(Object{conn: conn, id: message.Id, class: own}), nil
		},
		class: declared,
	}
	classes.Store(classIDs{serviceID, classID}, declared)
	register(schema.Type_CLASS, service, name, c)
	return c
}

// NullableClass is the codec of a class type that can hold null, from the codec of the
// class.
func NullableClass[T comparable](c Codec[T]) Codec[T] {
	c.nullable = true
	return c
}

// The codec of the value of a procedure that returns nothing
var noneCodec = Codec[struct{}]{
	encode:   func(struct{}) ([]byte, error) { return nil, nil },
	decode:   func(*Connection, []byte) (struct{}, error) { return struct{}{}, nil },
	nullable: true,
}

// The items of a List, Set or Tuple message, each the nested encoding of a value
func encodeItems[T any](encodeNested func(T) ([]byte, error), values func(yield func(T) bool), count int) ([][]byte, error) {
	items := make([][]byte, 0, count)
	for x := range values {
		data, err := encodeNested(x)
		if err != nil {
			return nil, err
		}
		items = append(items, data)
	}
	return items, nil
}

// A Dictionary message of entries, each the nested encodings of a key and value
func encodeEntries[K, V any](encodeKey func(K) ([]byte, error), encodeValue func(V) ([]byte, error), entries func(yield func(K, V) bool), count int) ([]byte, error) {
	dictionary := &schema.Dictionary{Entries: make([]*schema.DictionaryEntry, 0, count)}
	for k, x := range entries {
		kd, err := encodeKey(k)
		if err != nil {
			return nil, err
		}
		vd, err := encodeValue(x)
		if err != nil {
			return nil, err
		}
		dictionary.Entries = append(dictionary.Entries, &schema.DictionaryEntry{Key: kd, Value: vd})
	}
	return marshal(dictionary)
}

func marshal(message proto.Message) ([]byte, error) {
	data, err := proto.Marshal(message)
	if err != nil {
		return nil, encodingError("%v", err)
	}
	return data, nil
}

func unmarshal(data []byte, message proto.Message) error {
	if err := proto.Unmarshal(data, message); err != nil {
		return encodingError("malformed message: %v", err)
	}
	return nil
}

// List is the codec of a list, as a slice. A nil slice encodes as an empty list.
func List[T any](item Codec[T]) Codec[[]T] {
	return Codec[[]T]{
		encode: func(v []T) ([]byte, error) {
			items, err := encodeItems(item.encodeNested, slices.Values(v), len(v))
			if err != nil {
				return nil, err
			}
			return marshal(&schema.List{Items: items})
		},
		decode: func(conn *Connection, data []byte) ([]T, error) {
			var list schema.List
			if err := unmarshal(data, &list); err != nil {
				return nil, err
			}
			v := make([]T, len(list.Items))
			for i, x := range list.Items {
				var err error
				if v[i], err = item.decodeNested(conn, x); err != nil {
					return nil, err
				}
			}
			return v, nil
		},
	}
}

// Set is the codec of a set, as a map to empty structs. A nil map encodes as an empty set.
func Set[T comparable](item Codec[T]) Codec[map[T]struct{}] {
	return Codec[map[T]struct{}]{
		encode: func(v map[T]struct{}) ([]byte, error) {
			items, err := encodeItems(item.encodeNested, maps.Keys(v), len(v))
			if err != nil {
				return nil, err
			}
			return marshal(&schema.Set{Items: items})
		},
		decode: func(conn *Connection, data []byte) (map[T]struct{}, error) {
			var set schema.Set
			if err := unmarshal(data, &set); err != nil {
				return nil, err
			}
			v := make(map[T]struct{}, len(set.Items))
			for _, x := range set.Items {
				key, err := item.decodeNested(conn, x)
				if err != nil {
					return nil, err
				}
				v[key] = struct{}{}
			}
			return v, nil
		},
	}
}

// Dictionary is the codec of a dictionary, as a map. A nil map encodes as an empty
// dictionary.
func Dictionary[K comparable, V any](key Codec[K], value Codec[V]) Codec[map[K]V] {
	return Codec[map[K]V]{
		encode: func(v map[K]V) ([]byte, error) {
			return encodeEntries(key.encodeNested, value.encodeNested, maps.All(v), len(v))
		},
		decode: func(conn *Connection, data []byte) (map[K]V, error) {
			var dictionary schema.Dictionary
			if err := unmarshal(data, &dictionary); err != nil {
				return nil, err
			}
			v := make(map[K]V, len(dictionary.Entries))
			for _, entry := range dictionary.Entries {
				k, err := key.decodeNested(conn, entry.Key)
				if err != nil {
					return nil, err
				}
				if v[k], err = value.decodeNested(conn, entry.Value); err != nil {
					return nil, err
				}
			}
			return v, nil
		},
	}
}

// StructField is a field of a structure or tuple, which SetFields gives a structure's codec.
type StructField[S any] struct {
	encode func(*S) ([]byte, error)
	decode func(*Connection, []byte, *S) error
}

// Field is a field of a structure or tuple, with its codec and its address in the
// structure.
func Field[S, F any](codec Codec[F], field func(*S) *F) StructField[S] {
	return StructField[S]{
		encode: func(s *S) ([]byte, error) { return codec.encodeNested(*field(s)) },
		decode: func(conn *Connection, data []byte, s *S) error {
			v, err := codec.decodeNested(conn, data)
			*field(s) = v
			return err
		},
	}
}

// Struct is the codec of a service's structure. Its package gives the fields with SetFields
// as it initializes, once the codecs of the fields exist, as a structure can hold itself
// through a list.
func Struct[S any](service, name string) Codec[S] {
	fields := new([]StructField[S])
	c := structCodec(fields)
	c.fields = fields
	register(schema.Type_STRUCT, service, name, c)
	return c
}

// SetFields gives the fields of a structure's codec, in order. Every copy of the codec has
// them.
func SetFields[S any](c Codec[S], fields ...StructField[S]) {
	*c.fields = fields
}

// The codec of a tuple, with its fields in order
func fieldsCodec[S any](fields ...StructField[S]) Codec[S] {
	return structCodec(&fields)
}

// The codec of a structure or tuple, with its fields in order
func structCodec[S any](fields *[]StructField[S]) Codec[S] {
	return Codec[S]{
		encode: func(v S) ([]byte, error) {
			items := make([][]byte, len(*fields))
			for i, f := range *fields {
				var err error
				if items[i], err = f.encode(&v); err != nil {
					return nil, err
				}
			}
			return marshal(&schema.Tuple{Items: items})
		},
		decode: func(conn *Connection, data []byte) (S, error) {
			var v S
			items, err := tupleItems(data, len(*fields))
			if err != nil {
				return v, err
			}
			for i, f := range *fields {
				if err := f.decode(conn, items[i], &v); err != nil {
					return v, err
				}
			}
			return v, nil
		},
	}
}

// The items of a Tuple message, of which there are at least count. Items past them are
// ignored.
func tupleItems(data []byte, count int) ([][]byte, error) {
	var tuple schema.Tuple
	if err := unmarshal(data, &tuple); err != nil {
		return nil, err
	}
	if len(tuple.Items) < count {
		return nil, encodingError("%d items, where %d are expected", len(tuple.Items), count)
	}
	return tuple.Items, nil
}

const nullMessage = "null in a position that cannot hold null"
