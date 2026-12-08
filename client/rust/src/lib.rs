//! A client for [kRPC](https://krpc.github.io/krpc), the Remote Procedure Call server for
//! Kerbal Space Program.
//!
//! Each service is a module, such as `space_center`. Each member of a service makes its call,
//! and blocks until the result arrives:
//!
//! ```no_run
//! # #[cfg(feature = "space-center")]
//! # mod example {
//! use krpc::space_center::SpaceCenter;
//! use krpc::{Connection, Options};
//!
//! # fn example() -> krpc::Result<()> {
//! let conn = Connection::connect(Options::new().name("Example"))?;
//! let sc = SpaceCenter::new(&conn);
//! let vessel = sc.active_vessel()?.expect("no active vessel");
//! println!("{}", vessel.name()?);
//! vessel.control()?.set_throttle(1.0)?;
//! # Ok(())
//! # }
//! # }
//! ```
//!
//! An argument with a default is an `Option`, where `None` takes the default. The `_call`
//! form of a member returns its [`Call`], which adds a stream:
//!
//! ```no_run
//! # #[cfg(feature = "space-center")]
//! # mod example {
//! # use krpc::space_center::SpaceCenter;
//! # fn example(sc: SpaceCenter) -> krpc::Result<()> {
//! let vessel = sc.active_vessel()?.expect("no active vessel");
//! let frame = vessel.orbit()?.body()?.reference_frame()?;
//! let flight = vessel.flight(Some(Some(&frame)))?;
//! let altitude = flight.mean_altitude_call().stream()?;
//! while altitude.get()? < 10_000.0 {
//!     altitude.changed()?;
//! }
//! # Ok(())
//! # }
//! # }
//! ```
//!
//! The connection runs on a thread of its own, so streams update while the program blocks.
//!
//! A class dereferences to its base class, whose members it has through `Deref`, and converts
//! into it with `From`. An object returned as a base class holds its own class, which
//! [`cast`] converts it to.
//!
//! The `_call` form of a member returns a [`Call`], which async code awaits. An async program
//! connects with [`Connection::connect_async`], and each method of the connection that blocks has
//! an `_async` form:
//!
//! ```no_run
//! # #[cfg(feature = "space-center")]
//! # mod example {
//! use krpc::space_center::SpaceCenter;
//! use krpc::{Connection, Options};
//!
//! # async fn example() -> krpc::Result<()> {
//! let conn = Connection::connect_async(Options::new().name("Example")).await?;
//! let sc = SpaceCenter::new(&conn);
//! let vessel = sc.active_vessel_call().await?.expect("no active vessel");
//! let altitude = vessel.flight_call(None).await?.mean_altitude_call();
//! let altitude = altitude.stream_async().await?;
//! while altitude.get_async().await? < 10_000.0 {
//!     altitude.changed_async().await?;
//! }
//! # Ok(())
//! # }
//! # }
//! ```
//!
//! A member, and each blocking method of the connection, panics when called from within an async
//! runtime.
//!
//! A stream is also a [`futures_core::Stream`] of its values, and an [`Event`] is awaited to
//! wait for it to fire.
//!
//! A server side function, built with the [`krpc::Expression`] stubs, runs or streams at a
//! Rust type, as [`function`] describes.
//!
//! A call fails with an [`Error`]. Each exception a service lists has a type in its module,
//! which [`Error::is`] and [`Error::downcast`] match:
//!
//! ```no_run
//! # #[cfg(feature = "space-center")]
//! # mod example {
//! use krpc::krpc::InvalidOperationError;
//! # use krpc::space_center::SpaceCenter;
//!
//! # fn example(sc: SpaceCenter) -> krpc::Result<()> {
//! match sc.reputation() {
//!     Ok(reputation) => println!("{reputation}"),
//!     Err(e) if e.is::<InvalidOperationError>() => println!("a sandbox game"),
//!     Err(e) => return Err(e),
//! }
//! # Ok(())
//! # }
//! # }
//! ```

mod call;
mod client;
mod codec;
mod error;
pub mod function;
mod object;
mod stream;

/// The messages of the kRPC protocol, generated from `krpc.proto`. No API a program uses names
/// them, so a release of prost changes no API of the crate.
#[allow(clippy::all)]
mod schema;

mod services;
pub use services::*;

pub use call::{Call, CallFuture, CallTemplate, EventCall, Procedure};
pub use client::{Connection, Options, default_socket_path};
pub use error::{
    ArgumentError, ConnectionError, ConnectionStatus, DisconnectReason, EncodingError, Error,
    Exception, Result, ServerError, StreamError,
};
pub use object::{RemoteObject, cast, object_id};
pub use stream::{Event, Stream, StreamRef};

// The crates whose types the API holds, so that a program needs no matching version of its own
pub use bitflags;
pub use futures_core;

/// The interface between the runtime and the generated stubs, which programs do not use. It
/// is stable within a major version, so stubs generated for one release build against the
/// later releases of that major version.
#[doc(hidden)]
pub mod __private {
    pub use crate::call::{call, event_call, template};
    pub mod codec {
        pub use crate::codec::*;
    }
    pub use crate::error::RegisteredException;
    pub use crate::function::is_type;
    pub use crate::object::{ClassInfo, Object, Registered, is_class};
    pub use inventory;
    pub mod schema {
        pub use crate::schema::*;
    }

    /// The hooks of the conformance tests
    #[cfg(feature = "test-hooks")]
    pub use crate::{call::call_template, client::arm_write_fault};
}
