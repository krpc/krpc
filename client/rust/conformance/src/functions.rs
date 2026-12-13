//! The server side function commands, with the Rust type for each type the driver names

use std::collections::HashMap;

use krpc::__private::schema::ProcedureCall;
use krpc::function::Argument;
use krpc::krpc::Expression;
use krpc::{CallTemplate, Connection};

use crate::krpc_dispatch::Expression as ExpressionKind;
use crate::streams::EventKind;
use crate::test_service_dispatch as d;
use crate::testee::{self, command::Command as C};
use crate::values::*;

/// Expands to a match over the types the driver names, calling $with for each with the kind
/// of its values
macro_rules! types {
    ($type:expr, $with:ident!($($args:tt)*)) => {
        match $type {
            "double" => $with!($($args)*, Double),
            "float" => $with!($($args)*, Float),
            "sint32" => $with!($($args)*, Sint32),
            "sint64" => $with!($($args)*, Sint64),
            "uint32" => $with!($($args)*, Uint32),
            "uint64" => $with!($($args)*, Uint64),
            "bool" => $with!($($args)*, Bool),
            "string" => $with!($($args)*, Str),
            "bytes" => $with!($($args)*, Bytes),
            "TestClass" => $with!($($args)*, d::TestClass),
            "TestEnum" => $with!($($args)*, d::TestEnum),
            "TestFlags" => $with!($($args)*, d::TestFlags),
            "TestStruct" => $with!($($args)*, d::TestStruct),
            "nullable sint32" => $with!($($args)*, Nullable<Sint32>),
            "list(sint32)" => $with!($($args)*, List<Sint32>),
            "list(sint64)" => $with!($($args)*, List<Sint64>),
            "list(string)" => $with!($($args)*, List<Str>),
            "list(nullable sint32)" => $with!($($args)*, List<Nullable<Sint32>>),
            "list(nullable TestClass)" => $with!($($args)*, List<Nullable<d::TestClass>>),
            "set(sint32)" => $with!($($args)*, Set<Sint32>),
            "tuple(sint32)" => $with!($($args)*, Array<Sint32, 1>),
            "tuple(sint32,bool)" => $with!($($args)*, Tuple2<Sint32, Bool>),
            "tuple(sint32,nullable TestClass)" => {
                $with!($($args)*, Tuple2<Sint32, Nullable<d::TestClass>>)
            }
            "dictionary(string,list(sint32))" => {
                $with!($($args)*, Dictionary<Str, List<Sint32>>)
            }
            "dictionary(string,nullable TestClass)" => {
                $with!($($args)*, Dictionary<Str, Nullable<d::TestClass>>)
            }
            x => Err(unsupported(format!("the testee has no function type {x}"))),
        }
    };
}

fn argument<C: Conv>(value: &Value) -> R<Box<dyn Argument>>
where
    C::T: krpc::function::Value,
{
    Ok(Box::new(C::arg(value)?))
}

macro_rules! argument_as {
    ($value:expr, $kind:ty) => {
        argument::<$kind>($value)
    };
}

macro_rules! run_as {
    ($function:expr, $arguments:expr, $kind:ty) => {
        Ok(<$kind>::result(&method!(
            $function.run_async::<<$kind as Conv>::T>($arguments),
            $function.run::<<$kind as Conv>::T>($arguments)
        )?))
    };
}

macro_rules! stream_as {
    ($function:expr, $kind:ty) => {
        Ok(crate::streams::stream_of(
            method!(
                $function.stream_async::<<$kind as Conv>::T>(),
                $function.stream::<<$kind as Conv>::T>()
            )?,
            <$kind>::result,
        ))
    };
}

fn function(value: Option<&Value>) -> R<Expression> {
    let value = value.ok_or_else(|| other("no function"))?;
    ExpressionKind::arg(value)
}

/// The call of an invoke, as the stubs build it for a stream, or as its call template
fn procedure_call(client: &Connection, c: &testee::Invoke, template: bool) -> R<CallTemplate<()>> {
    Ok(krpc::__private::call_template(message(
        client, c, template,
    )?))
}

fn message(client: &Connection, c: &testee::Invoke, template: bool) -> R<ProcedureCall> {
    crate::check_not_through(c)?;
    let service = c.service.as_str();
    dispatch!(
        service,
        |d| if template {
            d::template(&c.procedure)
        } else {
            d::procedure_call(client, &c.procedure, &c.arguments, c.bound)
        },
        Err(unsupported(format!(
            "the testee cannot call service {service}"
        )))
    )
}

async fn run(c: &testee::RunFunction) -> R<Value> {
    let function = function(c.function.as_ref())?;
    if c.arguments.len() != c.argument_types.len() {
        return Err(other("each argument needs a type"));
    }
    let mut arguments = Vec::new();
    for (value, typ) in c.arguments.iter().zip(&c.argument_types) {
        arguments.push(types!(typ.as_str(), argument_as!(value))?);
    }
    if c.r#type.is_empty() {
        method!(
            function.run_async::<()>(arguments),
            function.run::<()>(arguments)
        )?;
        return Ok(result_null());
    }
    types!(c.r#type.as_str(), run_as!(function, arguments))
}

async fn stream(
    c: &testee::AddFunctionStream,
) -> R<std::sync::Arc<dyn crate::streams::StreamHandle>> {
    let function = function(c.function.as_ref())?;
    if c.r#type.is_empty() {
        return Ok(crate::streams::stream_of(
            method!(function.stream_async::<()>(), function.stream::<()>())?,
            crate::streams::result_void,
        ));
    }
    types!(c.r#type.as_str(), stream_as!(function))
}

/// Runs a server side function command, or returns None for another command
pub async fn command(
    command: &testee::Command,
    reply: &mut testee::Reply,
) -> Option<R<Option<Value>>> {
    let result = match command.command.as_ref()? {
        C::Call(c) => {
            async {
                let client = crate::connected(command)?;
                let invoke = c.invoke.as_ref().ok_or_else(|| other("no invoke"))?;
                let call = procedure_call(&client, invoke, false)?;
                let function = method!(
                    Expression::call_call(&client, &call),
                    Expression::call(&client, &call)
                )?;
                Ok(Some(ExpressionKind::result(&function)))
            }
            .await
        }
        C::CallWithArguments(c) => {
            async {
                let client = crate::connected(command)?;
                let invoke = c.invoke.as_ref().ok_or_else(|| other("no invoke"))?;
                let call = procedure_call(&client, invoke, c.template)?;
                let mut arguments = HashMap::new();
                for (position, value) in &c.arguments {
                    arguments.insert(*position as i32, function(Some(value))?);
                }
                let function = method!(
                    Expression::call_with_arguments_call(&client, &call, &arguments),
                    Expression::call_with_arguments(&client, &call, &arguments)
                )?;
                Ok(Some(ExpressionKind::result(&function)))
            }
            .await
        }
        C::AddFunctionStream(c) => {
            async {
                let stream = stream(c).await?;
                crate::streams::reply_stream(reply, stream);
                Ok(None)
            }
            .await
        }
        C::CompileFunction(c) => {
            async {
                let function = function(c.function.as_ref())?;
                method!(function.compile_async(), function.compile())?;
                Ok(Some(result_none()))
            }
            .await
        }
        C::AddFunctionEvent(c) => {
            async {
                let function = function(c.function.as_ref())?;
                let event = method!(function.event_async(), function.event())?;
                Ok(Some(EventKind::result(&event)))
            }
            .await
        }
        C::RunFunction(c) => run(c).await.map(Some),
        _ => return None,
    };
    Some(result)
}
