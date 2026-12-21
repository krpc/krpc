Rust
====

This page covers using the kRPC Rust client with the ``KSA`` service. The
`kRPC Rust client guide <https://krpc.github.io/krpc/@KRPC_VERSION@/rust.html>`_ covers the client in full.

.. note::

   kRPC for KSA is experimental, and the client package does not yet include the ``KSA``
   service stubs. You add them from the release archive, as below, until a later release makes
   this easier.

Installing
----------

Add the client to your Cargo project. The ``KSA`` service needs none of its features, which are
the services of Kerbal Space Program:

.. code-block:: bash

   cargo add krpc-rust@@KRPC_VERSION@ --no-default-features

The stubs are a crate of their own, ``krpc-ksa``, in the ``rust`` folder of the ``stubs`` folder of
the release archive. Copy the ``stubs`` folder into your project, and add the crate by its path:

.. code-block:: bash

   cargo add --path stubs/rust

Connecting to the Server
------------------------

Each service is a module of the ``krpc_ksa`` crate, ``ksa`` or ``kfs``:

.. code-block:: rust

   use krpc_ksa::ksa::Ksa;

   fn main() -> krpc::Result<()> {
       let options = krpc::Options::new().name("Example");
       let conn = krpc::Connection::connect(options)?;
       let ksa = Ksa::new(&conn);
       let vehicle = ksa.active_vehicle()?.expect("no vehicle");
       println!("{}", vehicle.name()?);
       Ok(())
   }

The `kRPC Rust client guide <https://krpc.github.io/krpc/@KRPC_VERSION@/rust.html>`_ covers connecting, events and the client's other
features.

.. _rust-client-async:

Async Code
----------

Each member has a ``_call`` form, which returns the call for async code to await:

.. code-block:: rust

   let name = vehicle.name_call().await?;

The kRPC guide covers `async code <https://krpc.github.io/krpc/@KRPC_VERSION@/rust.html#rust-client-async>`__.

.. _rust-client-streams:

Streams
-------

The call also makes a stream of the member:

.. code-block:: rust

   let altitude = flight.mean_altitude_call().stream()?;
   println!("{}", altitude.get()?);

The kRPC guide covers `streams <https://krpc.github.io/krpc/@KRPC_VERSION@/rust.html#rust-client-streams>`__.

.. _rust-client-functions:

Server Side Functions
---------------------

A server side function takes the ``_call`` form of a member, or its ``_call_template`` form, which
names the procedure and leaves its arguments to the function. The kRPC guide covers `server side
functions <https://krpc.github.io/krpc/@KRPC_VERSION@/rust.html#rust-client-functions>`__.

API Reference
-------------

.. toctree::
   :maxdepth: 1

   rust/api/ksa
   rust/api/kfs
