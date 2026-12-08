//! Server side functions, built with the [`Expression`] and [`Type`] stubs of the `KRPC`
//! service. A function runs on the server, at a Rust type that the client checks against the
//! function's value type:
//!
//! ```no_run
//! use krpc::krpc::{Expression, Type};
//!
//! # fn example(conn: krpc::Connection) -> krpc::Result<()> {
//! let int = Type::int(&conn)?;
//! let x = Expression::parameter(&conn, "x", &int)?;
//! let n = Expression::parameter(&conn, "n", &int)?;
//! let body = Expression::subtract(&conn, &x, &n)?;
//! let function = Expression::lambda(&conn, &[x, n], &body)?;
//! assert_eq!(function.run::<i32>((6, 2))?, 4);
//! # Ok(())
//! # }
//! ```
//!
//! A function makes a call with `Expression::call`, which takes a member's `_call` form. A
//! [`CallTemplate`](crate::CallTemplate) names the procedure with no arguments, for
//! `Expression::call_with_arguments`, which computes each argument with a function:
//!
//! ```no_run
//! use std::collections::HashMap;
//!
//! use krpc::krpc::Expression;
//! use krpc::space_center::{Flight, SpaceCenter};
//!
//! # fn example(conn: krpc::Connection) -> krpc::Result<()> {
//! let sc = SpaceCenter::new(&conn);
//! let vessel = sc.active_vessel()?.expect("no active vessel");
//! let flight = Expression::call(&conn, &vessel.flight_call(None))?;
//! let arguments = HashMap::from([(0, flight)]);
//! let template = Flight::mean_altitude_call_template();
//! let altitude = Expression::call_with_arguments(&conn, &template, &arguments)?;
//! let stream = altitude.stream::<f64>()?;
//! # Ok(())
//! # }
//! ```

use std::collections::{HashMap, HashSet};
use std::hash::Hash;
use std::sync::Arc;

use crate::call::{Decoder, no_connection};
use crate::error::argument_error;
use crate::krpc::{Expression, Type};
use crate::schema::{self, r#type::TypeCode};
use crate::stream::{Stream, add_event, add_stream};
use crate::{Call, Connection, Event, Result, codec};

/// A Rust type of a server side function's value, or of an argument it is passed. The client
/// checks it against the type the server gives. An `Option` holds a value that can be null,
/// and `()` is the type of a function with no value.
pub trait Value: Sized + Send + Sync + 'static {
    /// Whether the type can hold null
    #[doc(hidden)]
    const NULLABLE: bool = false;
    /// Whether the type describes values of a server type, apart from whether it can hold
    /// null
    #[doc(hidden)]
    fn describes(typ: &schema::Type) -> bool;
    /// Whether the type describes a function's value, where None is no value
    #[doc(hidden)]
    fn describes_value(typ: Option<&schema::Type>) -> bool {
        typ.is_some_and(Self::describes)
    }
    /// Encodes a value, as it is held in a collection
    #[doc(hidden)]
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()>;
    /// Decodes a value, as it is held in a collection
    #[doc(hidden)]
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self>;
    /// Decodes a result, where None is a null
    #[doc(hidden)]
    fn result(client: Option<&Connection>, data: Option<&[u8]>) -> Result<Self> {
        codec::result(client, data, Self::decode)
    }
    /// Encodes an argument, or None for a null
    #[doc(hidden)]
    fn argument(&self) -> Result<Option<Vec<u8>>> {
        codec::item(self, Self::encode).map(Some)
    }
}

/// Whether a type describes a value a collection or structure holds, which carries a presence
/// bool where its type can hold null
fn describes_item<T: Value>(typ: &schema::Type) -> bool {
    T::NULLABLE == typ.nullable && T::describes(typ)
}

/// Whether a server type is an enumeration or structure of the given service and name
#[doc(hidden)]
pub fn is_type(typ: &schema::Type, code: TypeCode, service: &str, name: &str) -> bool {
    typ.code == code as i32 && typ.service == service && typ.name == name
}

/// Implements [`Value`] for a class, enumeration or structure of a service's stubs
#[doc(hidden)]
#[macro_export]
macro_rules! __function_value {
    ($type:ty, $code:ident, $service:literal, $name:literal) => {
        $crate::__function_value!(
            @impl $type,
            |typ| $crate::__private::is_type(
                typ,
                $crate::__private::schema::r#type::TypeCode::$code,
                $service,
                $name,
            ),
            <$type>::__encode,
            <$type>::__decode
        );
    };
    (@class $type:ty) => {
        $crate::__function_value!(
            @impl $type,
            |typ| $crate::__private::is_class(
                typ,
                <$type as $crate::RemoteObject>::__CLASS,
            ),
            $crate::__private::codec::enc_object,
            $crate::__private::codec::dec_object
        );
    };
    (@impl $type:ty, $describes:expr, $encode:expr, $decode:expr) => {
        impl $crate::function::Value for $type {
            fn describes(typ: &$crate::__private::schema::Type) -> bool {
                let describes: fn(&$crate::__private::schema::Type) -> bool = $describes;
                describes(typ)
            }
            fn encode(out: &mut ::std::vec::Vec<u8>, value: &Self) -> $crate::Result<()> {
                $encode(out, value)
            }
            fn decode(
                client: ::std::option::Option<&$crate::Connection>,
                data: &[u8],
            ) -> $crate::Result<Self> {
                $decode(client, data)
            }
        }
    };
}

macro_rules! scalar {
    ($type:ty, $code:ident, $encode:expr, $decode:expr) => {
        __function_value!(@impl $type, |typ| typ.code == TypeCode::$code as i32, $encode, $decode);
    };
}

scalar!(f64, Double, codec::enc_double, codec::dec_double);
scalar!(f32, Float, codec::enc_float, codec::dec_float);
scalar!(i32, Sint32, codec::enc_sint32, codec::dec_sint32);
scalar!(i64, Sint64, codec::enc_sint64, codec::dec_sint64);
scalar!(u32, Uint32, codec::enc_uint32, codec::dec_uint32);
scalar!(u64, Uint64, codec::enc_uint64, codec::dec_uint64);
scalar!(bool, Bool, codec::enc_bool, codec::dec_bool);
scalar!(
    String,
    String,
    codec::enc_string::<String>,
    codec::dec_string
);
scalar!(
    Vec<u8>,
    Bytes,
    codec::enc_bytes::<Vec<u8>>,
    codec::dec_bytes
);

impl Value for () {
    fn describes(_: &schema::Type) -> bool {
        false
    }
    fn describes_value(typ: Option<&schema::Type>) -> bool {
        typ.is_none()
    }
    fn encode(_: &mut Vec<u8>, _: &Self) -> Result<()> {
        Ok(())
    }
    fn decode(_: Option<&Connection>, _: &[u8]) -> Result<Self> {
        Ok(())
    }
    fn result(_: Option<&Connection>, _: Option<&[u8]>) -> Result<Self> {
        Ok(())
    }
}

impl<T: Value> Value for Option<T> {
    const NULLABLE: bool = true;
    fn describes(typ: &schema::Type) -> bool {
        T::describes(typ)
    }
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
        codec::enc_nullable(out, value, T::encode)
    }
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
        codec::dec_nullable(client, data, T::decode)
    }
    fn result(client: Option<&Connection>, data: Option<&[u8]>) -> Result<Self> {
        codec::result_nullable(client, data, T::decode)
    }
    fn argument(&self) -> Result<Option<Vec<u8>>> {
        match self {
            Some(x) => x.argument(),
            None => Ok(None),
        }
    }
}

impl<T: Value> Value for Vec<T> {
    fn describes(typ: &schema::Type) -> bool {
        typ.code == TypeCode::List as i32
            && typ.types.len() == 1
            && describes_item::<T>(&typ.types[0])
    }
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
        codec::enc_list(out, value, T::encode)
    }
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
        codec::dec_list(client, data, T::decode)
    }
}

impl<T: Value + Eq + Hash> Value for HashSet<T> {
    fn describes(typ: &schema::Type) -> bool {
        typ.code == TypeCode::Set as i32
            && typ.types.len() == 1
            && describes_item::<T>(&typ.types[0])
    }
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
        codec::enc_set(out, value, T::encode)
    }
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
        codec::dec_set(client, data, T::decode)
    }
}

impl<K: Value + Eq + Hash, V: Value> Value for HashMap<K, V> {
    fn describes(typ: &schema::Type) -> bool {
        typ.code == TypeCode::Dictionary as i32
            && typ.types.len() == 2
            && describes_item::<K>(&typ.types[0])
            && describes_item::<V>(&typ.types[1])
    }
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
        codec::enc_dictionary(out, value, K::encode, V::encode)
    }
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
        codec::dec_dictionary(client, data, K::decode, V::decode)
    }
}

/// A tuple whose values share one type
impl<T: Value, const N: usize> Value for [T; N] {
    fn describes(typ: &schema::Type) -> bool {
        typ.code == TypeCode::Tuple as i32
            && typ.types.len() == N
            && typ.types.iter().all(describes_item::<T>)
    }
    fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
        codec::enc_array(out, value, T::encode)
    }
    fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
        codec::dec_array(client, data, T::decode)
    }
}

macro_rules! tuple {
    ($count:literal, $enc:ident, $dec:ident, $($t:ident $i:tt),+) => {
        impl<$($t: Value),+> Value for ($($t,)+) {
            fn describes(typ: &schema::Type) -> bool {
                typ.code == TypeCode::Tuple as i32
                    && typ.types.len() == $count
                    $(&& describes_item::<$t>(&typ.types[$i]))+
            }
            fn encode(out: &mut Vec<u8>, value: &Self) -> Result<()> {
                codec::$enc(out, value, $($t::encode),+)
            }
            fn decode(client: Option<&Connection>, data: &[u8]) -> Result<Self> {
                codec::$dec(client, data, $($t::decode),+)
            }
        }

        impl<$($t: Argument),+> Arguments for ($($t,)+) {
            fn encode(&self, parameters: &[schema::Type]) -> Result<Vec<Option<Vec<u8>>>> {
                check_count(parameters, $count)?;
                Ok(vec![$(self.$i.encode_argument(&parameters[$i], $i)?),+])
            }
        }
    };
}

tuple!(1, enc_tuple1, dec_tuple1, A 0);
tuple!(2, enc_tuple2, dec_tuple2, A 0, B 1);
tuple!(3, enc_tuple3, dec_tuple3, A 0, B 1, C 2);
tuple!(4, enc_tuple4, dec_tuple4, A 0, B 1, C 2, D 3);
tuple!(5, enc_tuple5, dec_tuple5, A 0, B 1, C 2, D 3, E 4);
tuple!(6, enc_tuple6, dec_tuple6, A 0, B 1, C 2, D 3, E 4, F 5);

/// An argument of a run of a server side function, a [`Value`] of its parameter's type.
pub trait Argument: Send + Sync {
    /// Encodes the argument at a position, or None for a null
    #[doc(hidden)]
    fn encode_argument(&self, parameter: &schema::Type, position: usize)
    -> Result<Option<Vec<u8>>>;
}

impl<T: Value> Argument for T {
    fn encode_argument(
        &self,
        parameter: &schema::Type,
        position: usize,
    ) -> Result<Option<Vec<u8>>> {
        let position = position + 1;
        if !T::describes(parameter) {
            return Err(argument_error(format!(
                "argument {position} does not match the type of its parameter"
            )));
        }
        let argument = self.argument()?;
        if argument.is_none() && !parameter.nullable {
            return Err(argument_error(format!(
                "argument {position} is null, for a parameter that cannot hold null"
            )));
        }
        Ok(argument)
    }
}

/// The arguments of a run of a server side function, one per parameter: a tuple, `()` for
/// none, or a `Vec` of boxed arguments for a number known only at run time.
pub trait Arguments: Send {
    /// Encodes the arguments, at the types of the parameters
    #[doc(hidden)]
    fn encode(&self, parameters: &[schema::Type]) -> Result<Vec<Option<Vec<u8>>>>;
}

impl Arguments for () {
    fn encode(&self, parameters: &[schema::Type]) -> Result<Vec<Option<Vec<u8>>>> {
        check_count(parameters, 0)?;
        Ok(Vec::new())
    }
}

impl Arguments for Vec<Box<dyn Argument>> {
    fn encode(&self, parameters: &[schema::Type]) -> Result<Vec<Option<Vec<u8>>>> {
        check_count(parameters, self.len())?;
        self.iter()
            .zip(parameters)
            .enumerate()
            .map(|(i, (x, parameter))| x.encode_argument(parameter, i))
            .collect()
    }
}

fn check_count(parameters: &[schema::Type], count: usize) -> Result<()> {
    if parameters.len() != count {
        let plural = if parameters.len() == 1 { "" } else { "s" };
        let verb = if count == 1 { "is" } else { "are" };
        return Err(argument_error(format!(
            "the function takes {} argument{plural}, where {count} {verb} passed",
            parameters.len()
        )));
    }
    Ok(())
}

/// The value type of a function, None for a function with no value, and its parameter types
pub(crate) struct Signature {
    value: Option<schema::Type>,
    parameters: Vec<schema::Type>,
}

/// A type the server gives, from its object. Each property is a call.
async fn server_type(typ: Type) -> Result<schema::Type> {
    let (code, service, name, nullable, types) = tokio::try_join!(
        std::future::IntoFuture::into_future(typ.code_call()),
        std::future::IntoFuture::into_future(typ.service_call()),
        std::future::IntoFuture::into_future(typ.name_call()),
        std::future::IntoFuture::into_future(typ.nullable_call()),
        std::future::IntoFuture::into_future(typ.types_call()),
    )?;
    let mut items = Vec::new();
    for x in types {
        items.push(Box::pin(server_type(x)).await?);
    }
    Ok(schema::Type {
        code: code as i32,
        service,
        name,
        types: items,
        nullable,
        ..Default::default()
    })
}

/// The call of one of the server's procedures for functions, with the function its first
/// argument
fn function_call<T>(
    function: &Expression,
    procedure: &str,
    decode: Decoder<T>,
    arguments: impl IntoIterator<Item = Option<Result<schema::Argument>>>,
) -> Call<T> {
    let first = Some(codec::arg(0, function, codec::enc_object));
    let arguments = std::iter::once(first).chain(arguments);
    crate::call::call(function.connection(), "KRPC", procedure, decode, arguments)
}

impl Expression {
    /// The message of a call of one of the server's procedures, with the function its argument
    fn krpc_call(&self, procedure: &str) -> Result<schema::ProcedureCall> {
        function_call(self, procedure, codec::result_void, []).procedure_call()
    }

    /// The connection the function belongs to
    fn connection(&self) -> Option<&Connection> {
        crate::RemoteObject::__object(self).connection()
    }

    /// The function's value type and parameter types. Cached by the connection, as reading
    /// them makes a call per property of each type.
    async fn signature(&self) -> Result<Arc<Signature>> {
        let client = self.connection().ok_or_else(no_connection)?;
        let id = crate::object_id(self);
        if let Some(x) = client.state().signatures.get(&id) {
            return Ok(x.clone());
        }
        let value = match self.has_return_type_call().await? {
            true => Some(server_type(self.return_type_call().await?).await?),
            false => None,
        };
        let mut parameters = Vec::new();
        for x in self.parameter_types_call().await? {
            parameters.push(server_type(x).await?);
        }
        let signature = Arc::new(Signature { value, parameters });
        client.state().signatures.insert(id, signature.clone());
        Ok(signature)
    }

    /// Fails unless `T` describes the function's value, or is `()` for a function with no
    /// value
    fn check_value<T: Value>(signature: &Signature) -> Result<()> {
        if T::describes_value(signature.value.as_ref()) {
            return Ok(());
        }
        Err(argument_error(match signature.value {
            None => "the function has no value, so its type is ()",
            Some(_) => "the type does not describe the function's value",
        }))
    }

    fn check_no_parameters(signature: &Signature) -> Result<()> {
        if !signature.parameters.is_empty() {
            return Err(argument_error(
                "a function with parameters has no stream or event",
            ));
        }
        Ok(())
    }

    /// Runs the function once. The async form of [`Expression::run`].
    pub async fn run_async<T: Value>(&self, arguments: impl Arguments) -> Result<T> {
        let signature = self.signature().await?;
        Self::check_value::<T>(&signature)?;
        let arguments = arguments.encode(&signature.parameters)?;
        let arguments = codec::arg(1, &arguments, <Vec<Option<Vec<u8>>>>::encode);
        let data = function_call(
            self,
            "RunFunction",
            <Option<Vec<u8>>>::result,
            [Some(arguments)],
        )
        .await?;
        T::result(self.connection(), data.as_deref())
    }

    /// Adds a stream of the function's value. The async form of [`Expression::stream`].
    pub async fn stream_async<T: Value>(&self) -> Result<Stream<T>> {
        let signature = self.signature().await?;
        Self::check_no_parameters(&signature)?;
        Self::check_value::<T>(&signature)?;
        let client = self.connection().ok_or_else(no_connection)?;
        add_stream(client, self.krpc_call("AddFunctionStream")?, T::result).await
    }

    /// Adds an event over the function. The async form of [`Expression::event`].
    pub async fn event_async(&self) -> Result<Event> {
        let signature = self.signature().await?;
        Self::check_no_parameters(&signature)?;
        let client = self.connection().ok_or_else(no_connection)?;
        add_event(client, self.krpc_call("AddEvent")?).await
    }

    /// Compiles the function on the server. The async form of [`Expression::compile`].
    pub async fn compile_async(&self) -> Result<()> {
        function_call(self, "CompileFunction", codec::result_void, []).await
    }

    /// Runs the future on the function's connection, blocking the thread
    fn block_on<T: Send + 'static>(
        &self,
        future: impl Future<Output = Result<T>> + Send + 'static,
    ) -> Result<T> {
        let client = self.connection().ok_or_else(no_connection)?;
        client.block_on(future)
    }

    /// Runs the function once, in one game update or several for a function that waits, and
    /// returns its value. The arguments are passed to its parameters in order: a tuple, or `()`
    /// for none. Fails with [`Error::Argument`](crate::Error::Argument) when `T` does not
    /// describe the function's value or the arguments do not match its parameters, and with
    /// [`Error::Encoding`](crate::Error::Encoding) for a null value unless `T` is an `Option`.
    ///
    /// Panics when called from within an async runtime, as each of these methods does.
    pub fn run<T: Value>(&self, arguments: impl Arguments + 'static) -> Result<T> {
        let function = self.clone();
        self.block_on(async move { function.run_async(arguments).await })
    }

    /// Adds a stream of the function's value, which the server computes on each update. Each
    /// call adds a new stream. A `Stream<()>` runs a function with no value for its effects.
    /// Fails with [`Error::Argument`](crate::Error::Argument) when `T` does not describe the
    /// function's value, or the function has parameters. Reading a null value fails with
    /// [`Error::Encoding`](crate::Error::Encoding) unless `T` is an `Option`.
    pub fn stream<T: Value>(&self) -> Result<Stream<T>> {
        let function = self.clone();
        self.block_on(async move { function.stream_async().await })
    }

    /// Adds an event over the function, whose value is a `bool`. The event fires when the
    /// value becomes true. Each call adds a new event. Fails with
    /// [`Error::Argument`](crate::Error::Argument) when the function has parameters.
    pub fn event(&self) -> Result<Event> {
        let function = self.clone();
        self.block_on(async move { function.event_async().await })
    }

    /// Compiles the function on the server, so that its first run is as fast as later ones.
    pub fn compile(&self) -> Result<()> {
        let function = self.clone();
        self.block_on(async move { function.compile_async().await })
    }
}
