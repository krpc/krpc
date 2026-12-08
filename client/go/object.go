package krpc

import (
	"cmp"
	"fmt"
	"reflect"
	"strings"
	"sync"
)

// Object is a reference to an object on the server: its id, the connection that returned
// it, and its own class. The generated type of each class embeds an Object, through the
// types of its base classes. The zero value is null.
//
// Get an object from a call, or from another object with [As], and not by building a value
// of its class: an object built without its class compares unequal to the same object
// returned by a call.
type Object struct {
	conn *Connection
	id   uint64
	// The object's own class when the program has its package, and the class it was
	// declared as otherwise
	class *class
}

// ID is the server's id for the object.
func (o Object) ID() uint64 { return o.id }

// Connection is the connection that returned the object, which its methods call over.
func (o Object) Connection() *Connection { return o.conn }

// IsNull reports whether the object is null.
func (o Object) IsNull() bool { return o == Object{} }

// Equal reports whether two objects are the same object on the server, as their ids tell,
// whichever connections returned them. == also compares the connections.
func (o Object) Equal(other RemoteObject) bool { return o.id == idOf(other) }

// Compare orders two objects by their ids. It returns a negative number, zero or a positive
// number as the object orders before, with or after the other, as [cmp.Compare] does.
func (o Object) Compare(other RemoteObject) int { return cmp.Compare(o.id, idOf(other)) }

// The id of an object, zero for null
func idOf(obj RemoteObject) uint64 {
	if obj == nil {
		return 0
	}
	return obj.object().id
}

// String is the object's class and id, such as spacecenter.Vessel#42, or null.
func (o Object) String() string {
	if o.IsNull() {
		return "null"
	}
	if o.class == nil {
		return fmt.Sprintf("krpc.Object#%d", o.id)
	}
	return fmt.Sprintf("%s.%s#%d", strings.ToLower(o.class.service), o.class.name, o.id)
}

func (o Object) object() Object { return o }

// RemoteObject is a value of a class of a service. The type of each class implements it,
// through the Object it embeds.
type RemoteObject interface {
	object() Object
}

// As converts an object to the class T, which is the object's own class or one of its base
// classes, such as a Circle returned as a Shape. It reports false for a null object, or one
// whose class is neither.
func As[T RemoteObject](obj RemoteObject) (T, bool) {
	var zero T
	if obj == nil {
		return zero, false
	}
	o := obj.object()
	x, ok := classTypes.Load(reflect.TypeFor[T]())
	if !ok || o.IsNull() {
		return zero, false
	}
	target := x.(*class)
	if !o.class.derives(target) {
		return zero, false
	}
	return target.wrap(o).(T), true
}

// ClassOf is the service and name of an object's own class, or of the class it was declared
// as when the program does not have the package of its own class. It is empty for null.
func ClassOf(obj RemoteObject) (service, name string) {
	if obj == nil {
		return "", ""
	}
	o := obj.object()
	if o.class == nil {
		return "", ""
	}
	return o.class.service, o.class.name
}

// A class of a service
type class struct {
	service, name string
	// The class's base class, or nil
	base *class
	// A value of the class's Go type that holds an object
	wrap func(Object) any
}

// Whether the class is another class or derives from it
func (c *class) derives(other *class) bool {
	for ; c != nil; c = c.base {
		if c == other {
			return true
		}
	}
	return false
}

// The own class of an object declared as the class, from the ids of the Object message: the
// class with the ids when the program has it, and the declared class otherwise. The ids of a
// class not derived from the declared class are an encoding error.
func (c *class) ownClass(serviceID, classID uint32) (*class, error) {
	if serviceID == 0 {
		return c, nil
	}
	x, ok := classes.Load(classIDs{serviceID, classID})
	if !ok {
		return c, nil
	}
	own := x.(*class)
	if !own.derives(c) {
		return nil, encodingError("an object of class %s.%s is not of its declared class %s.%s",
			own.service, own.name, c.service, c.name)
	}
	return own, nil
}

// The ids of a class in the Object message
type classIDs struct{ service, class uint32 }

// The classes of the generated packages, by their ids and by their Go types
var classes, classTypes sync.Map

// ClassCodec is the codec of a class, which the codec of a class derived from it names as its
// base.
type ClassCodec interface {
	classOf() *class
}

func (c Codec[T]) classOf() *class { return c.class }
