package krpc

import (
	"bytes"
	"errors"
	"math"
	"testing"
)

func roundTrip[T any](t *testing.T, codec Codec[T], value T, encoded []byte) T {
	t.Helper()
	data, err := codec.Encode(value)
	if err != nil {
		t.Fatalf("Encode(%v): %v", value, err)
	}
	if !bytes.Equal(data, encoded) {
		t.Fatalf("Encode(%v) = %x, want %x", value, data, encoded)
	}
	decoded, err := codec.Decode(nil, data)
	if err != nil {
		t.Fatalf("Decode(%x): %v", data, err)
	}
	return decoded
}

func TestScalars(t *testing.T) {
	if v := roundTrip(t, Sint32, -1, []byte{0x01}); v != -1 {
		t.Errorf("sint32 = %d", v)
	}
	if v := roundTrip(t, Uint64, math.MaxUint64, []byte{0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x01}); v != math.MaxUint64 {
		t.Errorf("uint64 = %d", v)
	}
	if v := roundTrip(t, String, "jebediah", append([]byte{8}, "jebediah"...)); v != "jebediah" {
		t.Errorf("string = %q", v)
	}
	if v := roundTrip(t, Double, math.Inf(-1), []byte{0, 0, 0, 0, 0, 0, 0xf0, 0xff}); !math.IsInf(v, -1) {
		t.Errorf("double = %v", v)
	}
}

func TestOutOfRange(t *testing.T) {
	var encodingErr *EncodingError
	// 2^32 is past a uint32, and 2 is not a bool
	if _, err := Uint32.Decode(nil, []byte{0x80, 0x80, 0x80, 0x80, 0x10}); !errors.As(err, &encodingErr) {
		t.Errorf("uint32 decoded 2^32 with error %v", err)
	}
	if _, err := Bool.Decode(nil, []byte{2}); !errors.As(err, &encodingErr) {
		t.Errorf("bool decoded 2 with error %v", err)
	}
	if _, err := Sint32.Decode(nil, []byte{0x01, 0x00}); !errors.As(err, &encodingErr) {
		t.Errorf("sint32 decoded a leftover byte with error %v", err)
	}
}

func TestNullable(t *testing.T) {
	codec := List(Nullable(Sint32))
	x := int32(42)
	// Each item carries a presence bool
	v := roundTrip(t, codec, []*int32{&x, nil}, []byte{0x0a, 0x02, 0x01, 0x54, 0x0a, 0x01, 0x00})
	if len(v) != 2 || *v[0] != 42 || v[1] != nil {
		t.Errorf("list = %v", v)
	}
	if _, err := List(Sint32).Decode(nil, []byte{0x0a, 0x01, 0x00}); err != nil {
		t.Errorf("a list of non-nullable sint32 decoded with error %v", err)
	}
}

func TestNullObject(t *testing.T) {
	type thing struct{ Object }
	codec := Class("Test", "Thing", 1, 1, nil, func(o Object) thing { return thing{o} })
	if _, err := codec.Encode(thing{}); !errors.As(err, new(*UsageError)) {
		t.Error("a null object encoded at a position that cannot hold null")
	}
	nullable := NullableClass(codec)
	if arg := Arg(0, nullable, thing{}); arg.err != nil || !arg.argument.IsNull {
		t.Errorf("a null object argument is %v, %v", arg.argument, arg.err)
	}
}

func TestEnum(t *testing.T) {
	type mode int32
	if _, err := Enum[mode]("Test", "Mode", 0, 1, 2).Decode(nil, []byte{0x06}); err == nil {
		t.Error("an undeclared value decoded")
	}
	if v, err := Flags[mode]("Test", "Mode", 7).Decode(nil, []byte{0x0a}); err != nil || v != 5 {
		t.Errorf("flags decoded %d, %v", v, err)
	}
	if _, err := Flags[mode]("Test", "Mode", 7).Decode(nil, []byte{0x10}); err == nil {
		t.Error("a flag outside the mask decoded")
	}
}

func TestTuple(t *testing.T) {
	codec := Tuple2Codec(Sint32, Bool)
	v := roundTrip(t, codec, Tuple2[int32, bool]{1, true}, []byte{0x0a, 0x01, 0x02, 0x0a, 0x01, 0x01})
	if v.V0 != 1 || !v.V1 {
		t.Errorf("tuple = %v", v)
	}
	// An item past the type's is ignored, and a missing item fails
	if _, err := codec.Decode(nil, []byte{0x0a, 0x01, 0x02, 0x0a, 0x01, 0x01, 0x0a, 0x00}); err != nil {
		t.Errorf("an extra item failed: %v", err)
	}
	if _, err := codec.Decode(nil, []byte{0x0a, 0x01, 0x02}); err == nil {
		t.Error("a missing item decoded")
	}
}

func TestArray(t *testing.T) {
	codec := Array[[2]int32](Sint32)
	v := roundTrip(t, codec, [2]int32{1, 2}, []byte{0x0a, 0x01, 0x02, 0x0a, 0x01, 0x04})
	if v != [2]int32{1, 2} {
		t.Errorf("array = %v", v)
	}
	if _, err := codec.Decode(nil, []byte{0x0a, 0x01, 0x02}); err == nil {
		t.Error("a missing item decoded")
	}
	nested := Array[[1][2]int32](codec)
	roundTrip(t, nested, [1][2]int32{{1, 2}}, []byte{0x0a, 0x06, 0x0a, 0x01, 0x02, 0x0a, 0x01, 0x04})
}
