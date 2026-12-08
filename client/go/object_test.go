package krpc

import (
	"testing"

	"github.com/krpc/krpc-go/internal/schema"
)

type shape struct{ Object }

type circle struct{ shape }

type square struct{ shape }

var (
	shapeCodec  = Class("Test", "Shape", 7, 1, nil, func(o Object) shape { return shape{o} })
	circleCodec = Class("Test", "Circle", 7, 2, shapeCodec, func(o Object) circle { return circle{shape{o}} })
	squareCodec = Class("Test", "Square", 7, 3, shapeCodec, func(o Object) square { return square{shape{o}} })
)

func objectMessage(t *testing.T, id uint64, serviceID, classID uint32) []byte {
	t.Helper()
	data, err := marshal(&schema.Object{Id: id, ServiceId: serviceID, ClassId: classID})
	if err != nil {
		t.Fatal(err)
	}
	return data
}

func TestObjectOfItsOwnClass(t *testing.T) {
	s, err := shapeCodec.Decode(nil, objectMessage(t, 5, 7, 2))
	if err != nil {
		t.Fatal(err)
	}
	if service, name := ClassOf(s); service != "Test" || name != "Circle" {
		t.Errorf("the class is %s.%s", service, name)
	}
	c, ok := As[circle](s)
	if !ok || c.ID() != 5 {
		t.Errorf("As[circle] = %v, %v", c, ok)
	}
	if c.shape != s {
		t.Error("the circle as a shape is not the shape")
	}
	if _, ok := As[square](s); ok {
		t.Error("a circle converted to a square")
	}
	if _, ok := As[circle](shape{}); ok {
		t.Error("null converted to a circle")
	}
}

func TestObjectOfTheDeclaredClass(t *testing.T) {
	for _, data := range [][]byte{objectMessage(t, 5, 0, 0), objectMessage(t, 5, 7, 99)} {
		s, err := shapeCodec.Decode(nil, data)
		if err != nil {
			t.Fatal(err)
		}
		if _, name := ClassOf(s); name != "Shape" {
			t.Errorf("the class of %x is %s", data, name)
		}
	}
	if _, err := circleCodec.Decode(nil, objectMessage(t, 5, 7, 3)); err == nil {
		t.Error("a square decoded as a circle")
	}
}

func TestObjectString(t *testing.T) {
	obj, err := circleCodec.Decode(nil, objectMessage(t, 42, 7, 2))
	if err != nil {
		t.Fatal(err)
	}
	if s := obj.String(); s != "test.Circle#42" {
		t.Errorf("String() = %q", s)
	}
	if s := (circle{}).String(); s != "null" {
		t.Errorf("String() of null = %q", s)
	}
}
