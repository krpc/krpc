package krpc

// Tuple2 is a tuple of 2 values of mixed types. A tuple whose values share one type is an
// array, such as [3]float64, with the codec [Array].
type Tuple2[T0, T1 any] struct {
	V0 T0
	V1 T1
}

// Tuple2Codec is the codec of a tuple of 2 values of mixed types.
func Tuple2Codec[T0, T1 any](c0 Codec[T0], c1 Codec[T1]) Codec[Tuple2[T0, T1]] {
	return fieldsCodec(
		Field(c0, func(x *Tuple2[T0, T1]) *T0 { return &x.V0 }),
		Field(c1, func(x *Tuple2[T0, T1]) *T1 { return &x.V1 }),
	)
}

// Tuple3 is a tuple of 3 values of mixed types.
type Tuple3[T0, T1, T2 any] struct {
	V0 T0
	V1 T1
	V2 T2
}

// Tuple3Codec is the codec of a tuple of 3 values of mixed types.
func Tuple3Codec[T0, T1, T2 any](c0 Codec[T0], c1 Codec[T1], c2 Codec[T2]) Codec[Tuple3[T0, T1, T2]] {
	return fieldsCodec(
		Field(c0, func(x *Tuple3[T0, T1, T2]) *T0 { return &x.V0 }),
		Field(c1, func(x *Tuple3[T0, T1, T2]) *T1 { return &x.V1 }),
		Field(c2, func(x *Tuple3[T0, T1, T2]) *T2 { return &x.V2 }),
	)
}

// Tuple4 is a tuple of 4 values of mixed types.
type Tuple4[T0, T1, T2, T3 any] struct {
	V0 T0
	V1 T1
	V2 T2
	V3 T3
}

// Tuple4Codec is the codec of a tuple of 4 values of mixed types.
func Tuple4Codec[T0, T1, T2, T3 any](c0 Codec[T0], c1 Codec[T1], c2 Codec[T2], c3 Codec[T3]) Codec[Tuple4[T0, T1, T2, T3]] {
	return fieldsCodec(
		Field(c0, func(x *Tuple4[T0, T1, T2, T3]) *T0 { return &x.V0 }),
		Field(c1, func(x *Tuple4[T0, T1, T2, T3]) *T1 { return &x.V1 }),
		Field(c2, func(x *Tuple4[T0, T1, T2, T3]) *T2 { return &x.V2 }),
		Field(c3, func(x *Tuple4[T0, T1, T2, T3]) *T3 { return &x.V3 }),
	)
}

// Tuple5 is a tuple of 5 values of mixed types.
type Tuple5[T0, T1, T2, T3, T4 any] struct {
	V0 T0
	V1 T1
	V2 T2
	V3 T3
	V4 T4
}

// Tuple5Codec is the codec of a tuple of 5 values of mixed types.
func Tuple5Codec[T0, T1, T2, T3, T4 any](c0 Codec[T0], c1 Codec[T1], c2 Codec[T2], c3 Codec[T3], c4 Codec[T4]) Codec[Tuple5[T0, T1, T2, T3, T4]] {
	return fieldsCodec(
		Field(c0, func(x *Tuple5[T0, T1, T2, T3, T4]) *T0 { return &x.V0 }),
		Field(c1, func(x *Tuple5[T0, T1, T2, T3, T4]) *T1 { return &x.V1 }),
		Field(c2, func(x *Tuple5[T0, T1, T2, T3, T4]) *T2 { return &x.V2 }),
		Field(c3, func(x *Tuple5[T0, T1, T2, T3, T4]) *T3 { return &x.V3 }),
		Field(c4, func(x *Tuple5[T0, T1, T2, T3, T4]) *T4 { return &x.V4 }),
	)
}

// Tuple6 is a tuple of 6 values of mixed types.
type Tuple6[T0, T1, T2, T3, T4, T5 any] struct {
	V0 T0
	V1 T1
	V2 T2
	V3 T3
	V4 T4
	V5 T5
}

// Tuple6Codec is the codec of a tuple of 6 values of mixed types.
func Tuple6Codec[T0, T1, T2, T3, T4, T5 any](c0 Codec[T0], c1 Codec[T1], c2 Codec[T2], c3 Codec[T3], c4 Codec[T4], c5 Codec[T5]) Codec[Tuple6[T0, T1, T2, T3, T4, T5]] {
	return fieldsCodec(
		Field(c0, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T0 { return &x.V0 }),
		Field(c1, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T1 { return &x.V1 }),
		Field(c2, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T2 { return &x.V2 }),
		Field(c3, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T3 { return &x.V3 }),
		Field(c4, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T4 { return &x.V4 }),
		Field(c5, func(x *Tuple6[T0, T1, T2, T3, T4, T5]) *T5 { return &x.V5 }),
	)
}

// ArrayOf is the type of a tuple whose values share the type T: an array of 1 to 6 values.
type ArrayOf[T any] interface {
	~[1]T | ~[2]T | ~[3]T | ~[4]T | ~[5]T | ~[6]T
}

// Array is the codec of a tuple whose values share one type, as the array A, such as
// Array[[3]float64](Double).
func Array[A ArrayOf[T], T any](item Codec[T]) Codec[A] {
	var zero A
	fields := make([]StructField[A], len(zero))
	for i := range fields {
		fields[i] = Field(item, func(x *A) *T { return &(*x)[i] })
	}
	return fieldsCodec(fields...)
}
