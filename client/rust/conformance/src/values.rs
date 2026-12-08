//! Conversions between conformance Values and the client's values, and the objects the testee
//! holds by handle. Each object a call returns gets a new
//! handle, so two handles can refer to one server object.

use std::collections::{HashMap, HashSet};
use std::hash::Hash;
use std::marker::PhantomData;
use std::sync::Mutex;

use krpc::__private::Object;
use krpc::__private::codec as c;
use krpc::{Connection, RemoteObject};

pub use crate::testee::Value;
use crate::testee::{self, value::Value as V};

/// An error a command replies with
#[derive(Debug)]
pub enum TError {
    /// An error from the client
    Connection(krpc::Error),
    /// The client offers no way to do what the command asks
    Unsupported(String),
    /// The command's task was interrupted, which the blocking testee cannot do
    #[cfg_attr(not(feature = "async"), allow(dead_code))]
    Interrupt,
    /// Another failure of the testee
    Other(String),
}

impl From<krpc::Error> for TError {
    fn from(e: krpc::Error) -> Self {
        TError::Connection(e)
    }
}

pub type R<T> = Result<T, TError>;

pub fn unsupported(message: impl Into<String>) -> TError {
    TError::Unsupported(message.into())
}

pub fn other(message: impl Into<String>) -> TError {
    TError::Other(message.into())
}

// The objects the testee holds

struct Handles {
    next: u64,
    objects: HashMap<u64, Object>,
    // The connection an object made from an id belongs to
    client: Option<Connection>,
}

static HANDLES: std::sync::LazyLock<Mutex<Handles>> = std::sync::LazyLock::new(|| {
    Mutex::new(Handles {
        next: 1,
        objects: HashMap::new(),
        client: None,
    })
});

fn handles() -> std::sync::MutexGuard<'static, Handles> {
    HANDLES.lock().unwrap()
}

pub fn add_handle(object: &Object) -> u64 {
    let mut handles = handles();
    let handle = handles.next;
    handles.next += 1;
    handles.objects.insert(handle, object.clone());
    handle
}

pub fn clear_handles() {
    handles().objects.clear();
}

pub fn set_default_client(client: Option<Connection>) {
    handles().client = client;
}

// Arguments

pub fn is_null(value: &Value) -> bool {
    matches!(value.value, Some(V::Null(_)))
}

pub fn is_skipped(value: &Value) -> bool {
    matches!(value.value, Some(V::Skipped(_)))
}

/// The number of arguments is between the procedure's required and total parameters
pub fn count(procedure: &str, args: &[Value], required: usize, total: usize) -> R<()> {
    if args.len() < required || args.len() > total {
        return Err(unsupported(format!(
            "the testee cannot call {procedure} with {} arguments",
            args.len()
        )));
    }
    Ok(())
}

/// An argument for a required parameter, which Rust has no way to skip
pub fn required<C: Conv>(value: &Value) -> R<C::T> {
    if is_skipped(value) {
        return Err(unsupported(
            "Rust has no way to skip an argument with no default",
        ));
    }
    C::arg(value)
}

/// An argument for a parameter with a default, which is None when left off or skipped
pub fn optional<C: Conv>(args: &[Value], index: usize) -> R<Option<C::T>> {
    match args.get(index) {
        None => Ok(None),
        Some(x) if is_skipped(x) => Ok(None),
        Some(x) => C::arg(x).map(Some),
    }
}

fn mismatch(expected: &str, value: &Value) -> TError {
    if is_null(value) {
        return unsupported("the Rust type cannot hold null");
    }
    other(format!("not {expected}: {value:?}"))
}

/// An object of any class, for a command that takes an object of no static type
#[derive(Clone, Debug, PartialEq, Eq, PartialOrd, Ord, Hash)]
pub struct AnyObject(Object);

impl RemoteObject for AnyObject {
    const __CLASS: &'static krpc::__private::ClassInfo = &krpc::__private::ClassInfo {
        service: "",
        name: "",
        service_id: 0,
        class_id: 0,
        base: None,
    };

    fn __object(&self) -> &Object {
        &self.0
    }

    fn __wrap(object: Object) -> Self {
        Self(object)
    }
}

/// An object of a class, from a handle, or from its id for a handle of 0
pub fn arg_object<T: RemoteObject>(value: &Value) -> R<T> {
    let object = match &value.value {
        Some(V::Object(x)) => x,
        _ => return Err(mismatch("an object", value)),
    };
    let handles = handles();
    if object.handle == 0 {
        let client = handles
            .client
            .as_ref()
            .ok_or_else(|| other("not connected"))?;
        return Ok(T::__wrap(Object::new(Some(client), object.id, T::__CLASS)));
    }
    handles
        .objects
        .get(&object.handle)
        .cloned()
        .map(T::__wrap)
        .ok_or_else(|| other(format!("no object with handle {}", object.handle)))
}

/// An enum value from the member it names, which member looks up by the name the server gives
/// it, or from its number, which number looks up
pub fn arg_enum<E>(
    value: &Value,
    member: fn(&str) -> Option<E>,
    number: fn(i32) -> Option<E>,
) -> R<E> {
    match &value.value {
        Some(V::Enum(x)) if !x.member.is_empty() => {
            member(&x.member).ok_or_else(|| other(format!("no enum member {}", x.member)))
        }
        Some(V::Enum(x)) => number(x.value).ok_or_else(|| {
            unsupported("the Rust type cannot hold a value the enum does not declare")
        }),
        _ => Err(mismatch("an enum", value)),
    }
}

fn items<'a>(value: &'a Value, expected: &str) -> R<&'a [Value]> {
    match &value.value {
        Some(V::List(x)) | Some(V::Set(x)) | Some(V::Tuple(x)) => Ok(&x.items),
        Some(V::Struct(x)) => Ok(&x.fields),
        _ => Err(mismatch(expected, value)),
    }
}

/// The items of a tuple or the fields of a struct, which must number n
pub fn struct_fields(value: &Value, n: usize) -> R<&[Value]> {
    let items = items(value, "a tuple or struct")?;
    if items.len() != n {
        return Err(unsupported(format!(
            "the Rust type has {n} items, where the value has {}",
            items.len()
        )));
    }
    Ok(items)
}

// Results

fn value(v: V) -> Value {
    Value { value: Some(v) }
}

/// The result of a call that returns nothing
pub fn result_none() -> Value {
    Value::default()
}

pub fn result_null() -> Value {
    value(V::Null(true))
}

/// An object, with its own class
pub fn result_object<T: RemoteObject>(x: &T) -> Value {
    let object = x.__object();
    value(V::Object(testee::Object {
        handle: add_handle(object),
        id: object.id(),
        service: object.class().service.into(),
        name: object.class().name.into(),
    }))
}

pub fn result_enum(number: i32, service: &str, name: &str) -> Value {
    value(V::Enum(testee::Enum {
        service: service.into(),
        name: name.into(),
        value: number,
        declared: false,
        member: String::new(),
    }))
}

pub fn result_struct(service: &str, name: &str, fields: Vec<Value>) -> Value {
    value(V::Struct(testee::Struct {
        service: service.into(),
        name: name.into(),
        fields,
        declared: false,
    }))
}

// Kinds of value

/// A kind of value the driver names: its Rust type, the conversions of the type to and from a
/// Value, and the client's codec of the type. The dispatch of each service declares the kinds
/// of its classes, enums and structs.
pub trait Conv {
    type T;
    fn arg(value: &Value) -> R<Self::T>;
    fn result(x: &Self::T) -> Value;
    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()>;
    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T>;
}

macro_rules! scalar {
    ($kind:ident, $variant:ident, $type:ty, $enc:path, $dec:path) => {
        pub struct $kind;

        impl Conv for $kind {
            type T = $type;

            fn arg(value: &Value) -> R<$type> {
                match &value.value {
                    Some(V::$variant(x)) => Ok(x.clone()),
                    _ => Err(mismatch(stringify!($variant), value)),
                }
            }

            fn result(x: &$type) -> Value {
                value(V::$variant(x.clone()))
            }

            fn enc(out: &mut Vec<u8>, x: &$type) -> krpc::Result<()> {
                $enc(out, x)
            }

            fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<$type> {
                $dec(client, data)
            }
        }
    };
}

scalar!(Double, Double, f64, c::enc_double, c::dec_double);
scalar!(Float, Float, f32, c::enc_float, c::dec_float);
scalar!(Sint32, Sint32, i32, c::enc_sint32, c::dec_sint32);
scalar!(Sint64, Sint64, i64, c::enc_sint64, c::dec_sint64);
scalar!(Uint32, Uint32, u32, c::enc_uint32, c::dec_uint32);
scalar!(Uint64, Uint64, u64, c::enc_uint64, c::dec_uint64);
scalar!(Bool, Bool, bool, c::enc_bool, c::dec_bool);
scalar!(Str, String, String, c::enc_string, c::dec_string);
scalar!(Bytes, Bytes, Vec<u8>, c::enc_bytes, c::dec_bytes);

pub struct Nullable<A>(PhantomData<A>);

impl<A: Conv> Conv for Nullable<A> {
    type T = Option<A::T>;

    fn arg(value: &Value) -> R<Self::T> {
        if is_null(value) {
            return Ok(None);
        }
        A::arg(value).map(Some)
    }

    fn result(x: &Self::T) -> Value {
        x.as_ref().map_or_else(result_null, A::result)
    }

    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
        c::enc_nullable(out, x, A::enc)
    }

    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
        c::dec_nullable(client, data, A::dec)
    }
}

pub struct List<A>(PhantomData<A>);

impl<A: Conv> Conv for List<A> {
    type T = Vec<A::T>;

    fn arg(value: &Value) -> R<Self::T> {
        items(value, "a list")?.iter().map(A::arg).collect()
    }

    fn result(x: &Self::T) -> Value {
        value(V::List(testee::Items {
            items: x.iter().map(A::result).collect(),
        }))
    }

    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
        c::enc_list(out, x, A::enc)
    }

    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
        c::dec_list(client, data, A::dec)
    }
}

pub struct Set<A>(PhantomData<A>);

impl<A: Conv<T: Eq + Hash>> Conv for Set<A> {
    type T = HashSet<A::T>;

    fn arg(value: &Value) -> R<Self::T> {
        items(value, "a set")?.iter().map(A::arg).collect()
    }

    fn result(x: &Self::T) -> Value {
        value(V::Set(testee::Items {
            items: x.iter().map(A::result).collect(),
        }))
    }

    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
        c::enc_set(out, x, A::enc)
    }

    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
        c::dec_set(client, data, A::dec)
    }
}

pub struct Dictionary<K, A>(PhantomData<(K, A)>);

impl<K: Conv<T: Eq + Hash>, A: Conv> Conv for Dictionary<K, A> {
    type T = HashMap<K::T, A::T>;

    fn arg(value: &Value) -> R<Self::T> {
        let entries = match &value.value {
            Some(V::Dictionary(x)) => &x.entries,
            _ => return Err(mismatch("a dictionary", value)),
        };
        let default = Value::default();
        entries
            .iter()
            .map(|entry| {
                Ok((
                    K::arg(entry.key.as_ref().unwrap_or(&default))?,
                    A::arg(entry.value.as_ref().unwrap_or(&default))?,
                ))
            })
            .collect()
    }

    fn result(x: &Self::T) -> Value {
        value(V::Dictionary(testee::Entries {
            entries: x
                .iter()
                .map(|(k, v)| testee::Entry {
                    key: Some(K::result(k)),
                    value: Some(A::result(v)),
                })
                .collect(),
        }))
    }

    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
        c::enc_dictionary(out, x, K::enc, A::enc)
    }

    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
        c::dec_dictionary(client, data, K::dec, A::dec)
    }
}

macro_rules! tuple {
    ($kind:ident, $enc:ident, $dec:ident, $n:literal, $(($a:ident, $i:tt)),+) => {
        // One kind for each tuple the client has a codec for, which the test services use
        // only some of
        #[allow(dead_code)]
        pub struct $kind<$($a),+>(PhantomData<($($a,)+)>);

        impl<$($a: Conv),+> Conv for $kind<$($a),+> {
            type T = ($($a::T,)+);

            fn arg(value: &Value) -> R<Self::T> {
                let v = struct_fields(value, $n)?;
                Ok(($($a::arg(&v[$i])?,)+))
            }

            fn result(x: &Self::T) -> Value {
                value(V::Tuple(testee::Items {
                    items: vec![$($a::result(&x.$i)),+],
                }))
            }

            fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
                c::$enc(out, x, $($a::enc),+)
            }

            fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
                c::$dec(client, data, $($a::dec),+)
            }
        }
    };
}

tuple!(Tuple2, enc_tuple2, dec_tuple2, 2, (A, 0), (B, 1));
tuple!(Tuple3, enc_tuple3, dec_tuple3, 3, (A, 0), (B, 1), (C, 2));
tuple!(
    Tuple4,
    enc_tuple4,
    dec_tuple4,
    4,
    (A, 0),
    (B, 1),
    (C, 2),
    (D, 3)
);
tuple!(
    Tuple5,
    enc_tuple5,
    dec_tuple5,
    5,
    (A, 0),
    (B, 1),
    (C, 2),
    (D, 3),
    (E, 4)
);
tuple!(
    Tuple6,
    enc_tuple6,
    dec_tuple6,
    6,
    (A, 0),
    (B, 1),
    (C, 2),
    (D, 3),
    (E, 4),
    (F, 5)
);

/// A tuple whose values share one type, as an array
pub struct Array<A, const N: usize>(PhantomData<A>);

impl<A: Conv, const N: usize> Conv for Array<A, N> {
    type T = [A::T; N];

    fn arg(value: &Value) -> R<Self::T> {
        let items = struct_fields(value, N)?
            .iter()
            .map(A::arg)
            .collect::<R<Vec<_>>>()?;
        Ok(items
            .try_into()
            .unwrap_or_else(|_| unreachable!("struct_fields checks the count")))
    }

    fn result(x: &Self::T) -> Value {
        value(V::Tuple(testee::Items {
            items: x.iter().map(A::result).collect(),
        }))
    }

    fn enc(out: &mut Vec<u8>, x: &Self::T) -> krpc::Result<()> {
        c::enc_array(out, x, A::enc)
    }

    fn dec(client: Option<&Connection>, data: &[u8]) -> krpc::Result<Self::T> {
        c::dec_array(client, data, A::dec)
    }
}

// The language's operators, for values with no static type

/// The sign of the ordering of two values, checking that each comparison operator agrees with
/// it
pub fn ordering<T: PartialOrd>(a: &T, b: &T) -> R<i32> {
    let ordering = a
        .partial_cmp(b)
        .ok_or_else(|| other("the values have no order"))?;
    if (a < b) != ordering.is_lt()
        || (a <= b) != ordering.is_le()
        || (a > b) != ordering.is_gt()
        || (a >= b) != ordering.is_ge()
    {
        return Err(other("a comparison operator disagrees with the ordering"));
    }
    Ok(ordering as i32)
}

/// The language's hash of a value
pub fn hash_of<T: Hash>(x: &T) -> u64 {
    let mut hasher = std::hash::DefaultHasher::new();
    x.hash(&mut hasher);
    std::hash::Hasher::finish(&hasher)
}
