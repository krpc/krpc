use std::future::{Future, IntoFuture};
use std::marker::PhantomData;
use std::pin::Pin;
use std::task::{Context, Poll};

use crate::client::{Request, check_blocking};
use crate::error::{argument_error, encoding_error, server_error};
use crate::{Connection, Error, Result, schema};

/// The decoder of a call's result, where None is a null result
pub(crate) type Decoder<T> = fn(Option<&Connection>, Option<&[u8]>) -> Result<T>;

/// A call of a procedure, built without making it. The `_call` form of each member of a
/// service's stubs returns one, such as `flight.mean_altitude_call()`.
///
/// Await a call to make it from async code, or call [`Call::wait`] to block on it. A call also
/// adds a stream, or gives its message to build a server side function.
#[must_use = "a call does nothing until it is awaited or waited for"]
pub struct Call<T> {
    client: Option<Connection>,
    call: schema::ProcedureCall,
    error: Option<Error>,
    decode: Decoder<T>,
}

impl<T> Clone for Call<T> {
    fn clone(&self) -> Self {
        Self {
            client: self.client.clone(),
            call: self.call.clone(),
            error: self.error.clone(),
            decode: self.decode,
        }
    }
}

impl<T> std::fmt::Debug for Call<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(f, "Call({}.{})", self.call.service, self.call.procedure)
    }
}

impl<T> Call<T> {
    fn new(
        client: Option<&Connection>,
        service: &str,
        procedure: &str,
        decode: Decoder<T>,
    ) -> Self {
        Self {
            client: client.cloned(),
            call: schema::ProcedureCall {
                service: service.into(),
                procedure: procedure.into(),
                ..Default::default()
            },
            error: None,
            decode,
        }
    }

    fn arg(mut self, argument: Result<schema::Argument>) -> Self {
        match argument {
            Ok(argument) => self.call.arguments.push(argument),
            Err(e) => {
                self.error.get_or_insert(e);
            }
        }
        self
    }

    /// The message of the call. Fails when an argument could not be encoded.
    pub(crate) fn procedure_call(&self) -> Result<schema::ProcedureCall> {
        match &self.error {
            Some(e) => Err(e.clone()),
            None => Ok(self.call.clone()),
        }
    }

    /// The connection the call is made over.
    pub fn connection(&self) -> Option<&Connection> {
        self.client.as_ref()
    }

    /// The connection, the message of the call and its decoder, or the error of an argument
    pub(crate) fn parts(self) -> Result<(Connection, schema::ProcedureCall, Decoder<T>)> {
        if let Some(e) = self.error {
            return Err(e);
        }
        let client = self.client.ok_or_else(no_connection)?;
        Ok((client, self.call, self.decode))
    }
}

impl<T> Call<T> {
    /// Makes the call, and blocks the thread until its result arrives. The blocking form of
    /// awaiting the call.
    ///
    /// # Panics
    ///
    /// Panics when called from within an async runtime, where the call is awaited instead.
    pub fn wait(self) -> Result<T> {
        // Before the call is sent, which a panic would leave made
        check_blocking();
        let (client, call, decode) = self.parts()?;
        let result = client.submit(call, None)?.wait()?;
        decode_result(&client, &result, decode)
    }
}

/// A call of a procedure with its arguments, where None leaves out an argument with a default,
/// so that the server passes the default. The stubs build each call with this.
#[doc(hidden)]
pub fn call<T>(
    client: Option<&Connection>,
    service: &str,
    procedure: &str,
    decode: Decoder<T>,
    arguments: impl IntoIterator<Item = Option<Result<schema::Argument>>>,
) -> Call<T> {
    let arguments = arguments.into_iter();
    let mut call = Call::new(client, service, procedure, decode);
    call.call.arguments.reserve(arguments.size_hint().0);
    arguments.flatten().fold(call, Call::arg)
}

pub(crate) fn no_connection() -> Error {
    argument_error("a call needs a connection, which a null object has none of")
}

impl<T> IntoFuture for Call<T> {
    type Output = Result<T>;
    type IntoFuture = CallFuture<T>;

    fn into_future(self) -> CallFuture<T> {
        let request = self.parts().and_then(|(client, call, decode)| {
            let request = client.submit(call, None)?;
            Ok((client, request, decode))
        });
        CallFuture {
            state: Some(request),
        }
    }
}

/// An awaited [`Call`]. The request is sent as the call is awaited, and dropping the future
/// abandons it.
#[must_use = "a future does nothing unless it is awaited"]
pub struct CallFuture<T> {
    // The request, or the error that stopped it, until the future finishes
    state: Option<Result<(Connection, Request, Decoder<T>)>>,
}

impl<T> std::fmt::Debug for CallFuture<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.write_str("CallFuture")
    }
}

// The future holds no self-references, so pinning it pins nothing
impl<T> Unpin for CallFuture<T> {}

impl<T> Future for CallFuture<T> {
    type Output = Result<T>;

    fn poll(mut self: Pin<&mut Self>, cx: &mut Context<'_>) -> Poll<Result<T>> {
        let response = match self.state.as_mut().expect("polled after finishing") {
            Ok((_, request, _)) => Some(std::task::ready!(Pin::new(request).poll(cx))),
            Err(_) => None,
        };
        let (client, _, decode) = self.state.take().unwrap()?;
        Poll::Ready(decode_result(&client, &response.unwrap()?, decode))
    }
}

/// The value of a call's result, or the error it carries
pub(crate) fn decode_result<T>(
    client: &Connection,
    result: &schema::ProcedureResult,
    decode: Decoder<T>,
) -> Result<T> {
    if let Some(e) = &result.error {
        return Err(server_error(e));
    }
    if result.is_null {
        if !result.value.is_empty() {
            return Err(encoding_error("a null result has a value"));
        }
        return decode(Some(client), None);
    }
    decode(Some(client), Some(&result.value))
}

/// A call of a procedure that returns an event, which the `_call` form of such a member
/// returns. Call [`EventCall::event`] or await [`EventCall::event_async`] to make the call.
#[must_use = "a call does nothing until its event is added"]
#[derive(Clone, Debug)]
pub struct EventCall(Call<()>);

/// A call of a procedure that returns an event, with its arguments as [`call`] takes them
#[doc(hidden)]
pub fn event_call(
    client: Option<&Connection>,
    service: &str,
    procedure: &str,
    arguments: impl IntoIterator<Item = Option<Result<schema::Argument>>>,
) -> EventCall {
    EventCall(call(
        client,
        service,
        procedure,
        crate::codec::result_void,
        arguments,
    ))
}

impl EventCall {
    /// Makes the call, and blocks the thread until the event is added.
    ///
    /// # Panics
    ///
    /// Panics when called from within an async runtime, where [`EventCall::event_async`] is
    /// awaited instead.
    pub fn event(self) -> Result<crate::Event> {
        let (client, call, _) = self.0.parts()?;
        client
            .clone()
            .block_on(async move { crate::stream::add_event(&client, call).await })
    }

    /// Makes the call, and adds the event. The async form of [`EventCall::event`].
    ///
    /// Cancel safe: a dropped future removes the event its response adds.
    pub async fn event_async(self) -> Result<crate::Event> {
        let (client, call, _) = self.0.parts()?;
        crate::stream::add_event(&client, call).await
    }
}

/// The call of a procedure with no object and no arguments, which
/// [`Expression::call_with_arguments`](crate::krpc::Expression::call_with_arguments) takes. The
/// `_call_template` form of each member returns it.
pub struct CallTemplate<T> {
    call: schema::ProcedureCall,
    value: PhantomData<fn() -> T>,
}

impl<T> Clone for CallTemplate<T> {
    fn clone(&self) -> Self {
        Self {
            call: self.call.clone(),
            value: PhantomData,
        }
    }
}

impl<T> std::fmt::Debug for CallTemplate<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        write!(
            f,
            "CallTemplate({}.{})",
            self.call.service, self.call.procedure
        )
    }
}

/// The call template of a procedure
#[doc(hidden)]
pub fn template<T>(service: &str, procedure: &str) -> CallTemplate<T> {
    call_template(schema::ProcedureCall {
        service: service.into(),
        procedure: procedure.into(),
        ..Default::default()
    })
}

mod sealed {
    pub trait Sealed {}
}

/// A call of a procedure, which a member that takes a call, such as
/// [`Expression::call`](crate::krpc::Expression::call), takes: a [`Call`], an [`EventCall`] or a
/// [`CallTemplate`].
pub trait Procedure: sealed::Sealed {
    #[doc(hidden)]
    fn __procedure_call(&self) -> Result<schema::ProcedureCall>;
}

impl<T> sealed::Sealed for Call<T> {}

impl<T> Procedure for Call<T> {
    fn __procedure_call(&self) -> Result<schema::ProcedureCall> {
        self.procedure_call()
    }
}

impl sealed::Sealed for EventCall {}

impl Procedure for EventCall {
    fn __procedure_call(&self) -> Result<schema::ProcedureCall> {
        self.0.procedure_call()
    }
}

impl<T> sealed::Sealed for CallTemplate<T> {}

impl<T> Procedure for CallTemplate<T> {
    fn __procedure_call(&self) -> Result<schema::ProcedureCall> {
        Ok(self.call.clone())
    }
}

/// The call template of a call's message
#[doc(hidden)]
pub fn call_template<T>(call: schema::ProcedureCall) -> CallTemplate<T> {
    CallTemplate {
        call,
        value: PhantomData,
    }
}
