use std::collections::HashMap;
use std::fmt;
use std::hash::{Hash, Hasher};
use std::sync::LazyLock;

use crate::error::encoding_error;
use crate::{Connection, schema};

/// A class of a service, as the generated code describes it
#[doc(hidden)]
#[derive(Debug)]
pub struct ClassInfo {
    pub service: &'static str,
    pub name: &'static str,
    pub service_id: u32,
    pub class_id: u32,
    pub base: Option<&'static ClassInfo>,
}

impl ClassInfo {
    fn ids(&self) -> (u32, u32) {
        (self.service_id, self.class_id)
    }

    /// The class and its base classes, nearest first
    fn ancestors(&'static self) -> impl Iterator<Item = &'static ClassInfo> {
        std::iter::successors(Some(self), |x| x.base)
    }

    /// Whether the class is another class or derives from it
    fn derives(&'static self, other: &ClassInfo) -> bool {
        self.ancestors().any(|x| x.ids() == other.ids())
    }

    /// The own class of an object declared as the class, from the ids of the `Object`
    /// message: the class with the ids when the program has it, and the declared class
    /// otherwise. The ids of a class not derived from the declared class are an encoding
    /// error.
    pub(crate) fn own_class(
        &'static self,
        service_id: u32,
        class_id: u32,
    ) -> crate::Result<&'static ClassInfo> {
        if (service_id, class_id) == self.ids() {
            return Ok(self);
        }
        let Some(own) = CLASSES.get(&(service_id, class_id)).copied() else {
            return Ok(self);
        };
        if !own.derives(self) {
            return Err(encoding_error(format!(
                "an object of class {}.{} is not of its declared class {}.{}",
                own.service, own.name, self.service, self.name
            )));
        }
        Ok(own)
    }
}

/// A class the generated code registers, so that an object returned as a base class takes it
/// as its own class
#[doc(hidden)]
pub struct Registered(pub &'static ClassInfo);

inventory::collect!(Registered);

/// Whether a server type is a class related to a class of the stubs: the class itself, a base
/// class of it, or a class derived from it. The server checks the class of each argument, and
/// the client the class of each value it decodes.
pub fn is_class(typ: &schema::Type, class: &'static ClassInfo) -> bool {
    if typ.code != schema::r#type::TypeCode::Class as i32 {
        return false;
    }
    let named = |x: &ClassInfo| x.service == typ.service && x.name == typ.name;
    class.ancestors().any(named)
        || inventory::iter::<Registered>
            .into_iter()
            .any(|x| named(x.0) && x.0.derives(class))
}

/// The registered classes, by their ids
static CLASSES: LazyLock<HashMap<(u32, u32), &'static ClassInfo>> = LazyLock::new(|| {
    inventory::iter::<Registered>
        .into_iter()
        .map(|x| (x.0.ids(), x.0))
        .collect()
});

/// An object on the server, which a class of a service wraps: its id, the connection that
/// returned it, and its own class. Two objects are equal when they have the same id, whichever
/// connections returned them, and objects order by their ids.
#[doc(hidden)]
#[derive(Clone)]
pub struct Object {
    client: Option<Connection>,
    id: u64,
    // The object's own class when the program has its stubs, and the class it was declared as
    // otherwise
    class: &'static ClassInfo,
}

impl Object {
    /// The object with the given id and class, over a connection
    pub fn new(client: Option<&Connection>, id: u64, class: &'static ClassInfo) -> Self {
        Self {
            client: client.cloned(),
            id,
            class,
        }
    }

    pub fn id(&self) -> u64 {
        self.id
    }

    /// The connection the object belongs to, or None for an object decoded with no
    /// connection
    pub fn connection(&self) -> Option<&Connection> {
        self.client.as_ref()
    }

    pub fn class(&self) -> &'static ClassInfo {
        self.class
    }
}

impl PartialEq for Object {
    fn eq(&self, other: &Self) -> bool {
        self.id == other.id
    }
}

impl Eq for Object {}

impl PartialOrd for Object {
    fn partial_cmp(&self, other: &Self) -> Option<std::cmp::Ordering> {
        Some(self.cmp(other))
    }
}

impl Ord for Object {
    fn cmp(&self, other: &Self) -> std::cmp::Ordering {
        self.id.cmp(&other.id)
    }
}

impl Hash for Object {
    fn hash<H: Hasher>(&self, state: &mut H) {
        self.id.hash(state);
    }
}

/// The object's own class and id, such as `SpaceCenter.Vessel(42)`
impl fmt::Debug for Object {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{}.{}({})", self.class.service, self.class.name, self.id)
    }
}

/// A class of a service. The generated type of each class implements it.
pub trait RemoteObject: Clone {
    #[doc(hidden)]
    const __CLASS: &'static ClassInfo;
    #[doc(hidden)]
    fn __object(&self) -> &Object;
    #[doc(hidden)]
    fn __wrap(object: Object) -> Self;
}

/// The server's id for an object.
pub fn object_id(object: &impl RemoteObject) -> u64 {
    object.__object().id
}

/// Converts an object to the class `T`, which is the object's own class or one of its base
/// classes, such as a `SolarPanel` returned as a `Part`. Returns None for an object of
/// another class.
///
/// ```no_run
/// # fn example(part: &krpc::space_center::Part) -> krpc::Result<()> {
/// use krpc::space_center::SolarPanel;
/// if let Some(panel) = krpc::cast::<SolarPanel>(part) {
///     println!("{}", panel.energy_flow()?);
/// }
/// # Ok(())
/// # }
/// ```
pub fn cast<T: RemoteObject>(object: &impl RemoteObject) -> Option<T> {
    let object = object.__object();
    object
        .class
        .derives(T::__CLASS)
        .then(|| T::__wrap(object.clone()))
}

#[cfg(test)]
mod tests {
    use super::*;

    macro_rules! class {
        ($name:ident, $class_id:literal, $base:expr) => {
            #[derive(Clone, Debug)]
            struct $name(Object);

            impl RemoteObject for $name {
                const __CLASS: &'static ClassInfo = &ClassInfo {
                    service: "Test",
                    name: stringify!($name),
                    service_id: 0x7e57,
                    class_id: $class_id,
                    base: $base,
                };

                fn __object(&self) -> &Object {
                    &self.0
                }

                fn __wrap(object: Object) -> Self {
                    Self(object)
                }
            }

            inventory::submit! { Registered(<$name as RemoteObject>::__CLASS) }
        };
    }

    class!(Shape, 1, None);
    class!(Circle, 2, Some(Shape::__CLASS));
    class!(Square, 3, Some(Shape::__CLASS));
    class!(Other, 4, None);

    #[test]
    fn own_class_of_a_registered_class() {
        let class = Shape::__CLASS.own_class(0x7e57, 2).unwrap();
        assert_eq!(class.name, "Circle");
    }

    #[test]
    fn own_class_of_unknown_ids_is_the_declared_class() {
        assert_eq!(Shape::__CLASS.own_class(0, 0).unwrap().name, "Shape");
        assert_eq!(Shape::__CLASS.own_class(0x7e57, 99).unwrap().name, "Shape");
    }

    #[test]
    fn own_class_of_an_unrelated_class_is_an_error() {
        assert!(Circle::__CLASS.own_class(0x7e57, 4).is_err());
        assert!(Circle::__CLASS.own_class(0x7e57, 1).is_err());
    }

    #[test]
    fn cast_to_the_own_class_or_a_base() {
        let shape = Shape(Object::new(None, 7, Circle::__CLASS));
        assert_eq!(object_id(&cast::<Circle>(&shape).unwrap()), 7);
        assert!(cast::<Shape>(&shape).is_some());
        assert!(cast::<Square>(&shape).is_none());
        assert!(cast::<Other>(&shape).is_none());
    }

    #[test]
    fn debug_is_the_own_class_and_id() {
        let shape = Shape(Object::new(None, 7, Circle::__CLASS));
        assert_eq!(format!("{:?}", shape.0), "Test.Circle(7)");
    }

    fn class_type(name: &str) -> schema::Type {
        schema::Type {
            code: schema::r#type::TypeCode::Class as i32,
            service: "Test".into(),
            name: name.into(),
            ..Default::default()
        }
    }

    #[test]
    fn a_class_describes_its_bases_and_derived_classes() {
        assert!(is_class(&class_type("Circle"), Circle::__CLASS));
        assert!(is_class(&class_type("Shape"), Circle::__CLASS));
        assert!(is_class(&class_type("Circle"), Shape::__CLASS));
        assert!(!is_class(&class_type("Square"), Circle::__CLASS));
        assert!(!is_class(&class_type("Other"), Shape::__CLASS));
    }
}
