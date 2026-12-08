//! A client for [kRPC](https://krpc.github.io/krpc), the Remote Procedure Call server for
//! Kerbal Space Program.
//!
//! Each service is a module, such as [`krpc`]. Each member of a service makes its call, and
//! blocks until the result arrives:
//!
//! ```no_run
//! use krpc::krpc::Krpc;
//! use krpc::{Connection, Options};
//!
//! # fn example() -> krpc::Result<()> {
//! let conn = Connection::connect(Options::new().name("Example"))?;
//! let status = Krpc::new(&conn).get_status()?;
//! println!("{}", status.version);
//! # Ok(())
//! # }
//! ```
//!
//! An argument with a default is an `Option`, where `None` takes the default.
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
//! use krpc::krpc::Krpc;
//! use krpc::{Connection, Options};
//!
//! # async fn example() -> krpc::Result<()> {
//! let conn = Connection::connect_async(Options::new().name("Example")).await?;
//! let status = Krpc::new(&conn).get_status_call().await?;
//! println!("{}", status.version);
//! # Ok(())
//! # }
//! ```
//!
//! A member, and each blocking method of the connection, panics when called from within an async
//! runtime.

mod call;
mod client;
mod codec;
mod error;
mod object;

/// The messages of the kRPC protocol, generated from `krpc.proto`. No API a program uses names
/// them, so a release of prost changes no API of the crate.
#[allow(clippy::all)]
mod schema;

pub mod krpc;
pub mod std_lib;

pub use call::{Call, CallFuture};
pub use client::{Connection, Options, default_socket_path};
pub use error::{
    ArgumentError, ConnectionError, ConnectionStatus, DisconnectReason, EncodingError, Error,
    Result, ServerError,
};
pub use object::{RemoteObject, cast, object_id};

// The crates whose types the API holds, so that a program needs no matching version of its own
pub use bitflags;

/// The interface between the runtime and the generated stubs, which programs do not use. It
/// is stable within a major version, so stubs generated for one release build against the
/// later releases of that major version.
#[doc(hidden)]
pub mod __private {
    pub use crate::call::call;
    pub mod codec {
        pub use crate::codec::*;
    }
    pub use crate::object::{ClassInfo, Object, Registered};
    pub use inventory;
    pub mod schema {
        pub use crate::schema::*;
    }

    /// The hooks of the conformance tests
    #[cfg(feature = "test-hooks")]
    pub use crate::client::arm_write_fault;
}
