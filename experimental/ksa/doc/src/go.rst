Go
==

This page covers using the kRPC Go client with the ``KSA`` service. The
`kRPC Go client guide <https://krpc.github.io/krpc/@KRPC_VERSION@/go.html>`_ covers the client in full.

.. note::

   kRPC for KSA is experimental, and the client package does not yet include the ``KSA``
   service stubs. You add them from the release archive, as below, until a later release makes
   this easier.

Installing
----------

Add the client to your module:

.. code-block:: bash

   go get github.com/krpc/krpc-go@v@KRPC_VERSION@

The stubs are a module of their own, ``github.com/krpc/krpc-go/ksa``, in the ``go`` folder of the
``stubs`` folder of the release archive. Copy the ``stubs`` folder into your module, and point the
module path at it:

.. code-block:: bash

   go mod edit -replace github.com/krpc/krpc-go/ksa=./stubs/go

Import the stubs in your program, then run ``go mod tidy`` to add them to ``go.mod``.

Connecting to the Server
------------------------

Each service is a package, ``ksa`` or ``kfs``, and ``New`` makes the service over a connection:

.. code-block:: go

   package main

   import (
       "context"
       "fmt"
       "log"

       "github.com/krpc/krpc-go"
       "github.com/krpc/krpc-go/ksa/ksa"
   )

   func main() {
       ctx := context.Background()
       conn, err := krpc.Connect(ctx, krpc.Options{Name: "Example"})
       if err != nil {
           log.Fatal(err)
       }
       defer conn.Close()
       vehicle, err := ksa.New(conn).ActiveVehicle(ctx)
       if err != nil {
           log.Fatal(err)
       }
       name, err := vehicle.Name(ctx)
       if err != nil {
           log.Fatal(err)
       }
       fmt.Println(name)
   }

The `kRPC Go client guide <https://krpc.github.io/krpc/@KRPC_VERSION@/go.html>`_ covers connecting, streams, events
and the client's other features.

API Reference
-------------

.. toctree::
   :maxdepth: 1

   go/api/ksa
   go/api/kfs
