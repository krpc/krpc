.. _service-api-clientgen:

Generating Service Code for Static Clients
==========================================

Some of the client libraries dynamically construct the code necessary to interact with the server
when they connect. This means that these libraries will automatically pick up changes to service
code. Such client libraries include those for Python and Lua.
A generated Python module gives a service type hints and importable types, as described in
:ref:`python-other-mods`.

Other client libraries required code to be generated and compiled into them statically. They do not
automatically pick up changes to service code. Such client libraries include those for C++, C#,
Go and Rust.

Code for these 'static' libraries is generated using the krpc-clientgen tool. This is provided as
part of the :doc:`krpctools </krpctools>` Python package. It can be
installed using pip:

``pip install krpctools``

You can then run the script from the command line:

.. code-block:: console

   $ krpc-clientgen --help

   usage: krpc-clientgen [-h] [-v] [-o OUTPUT] [--reference-dir DIR]
                         [--include SERVICE=PATH]
                         [--client-module CLIENT_MODULE]
                         [--output-defs OUTPUT_DEFS]
                         language service input [input ...]

   Generate client source code for kRPC services.

   positional arguments:
     language              Language to generate (cnano, cpp, csharp, go,
                           java, java-class-index, js, python, rust) or path
                           to generator
     service               Name of service to generate. For java-class-index,
                           the services a jar holds, separated by commas
     input                 Path to service definition JSON file(s) or
                           assembly DLL(s). JSON files can give the
                           definitions of the services whose types a DLL's
                           service uses.

   options:
     -h, --help            show this help message and exit
     -v, --version         show program's version number and exit
     -o, --output OUTPUT   Path to write source code to. If not specified,
                           writes source code to standard output.
     --reference-dir DIR   When reading from an assembly DLL, a directory to
                           load the assemblies the service references from,
                           such as the game's managed assemblies. Can be
                           repeated.
     --include SERVICE=PATH
                           Include the generated code of another service,
                           whose types the service uses, from the given path.
                           Required by the C++ and C nano generators for each
                           such service. For Python, JavaScript and Go, the
                           path is the module or package of the service,
                           which defaults to the one it ships in.
     --client-module CLIENT_MODULE
                           For JavaScript, the module the generated code
                           imports the client's functions from. Defaults to
                           the client's package, @krpc-org/krpc. For Rust,
                           the path of the client's crate. Defaults to
                           krpc.
     --output-defs OUTPUT_DEFS
                           When generating client code from a DLL, output the
                           service definitions to the given JSON file

Client code can be generated either directly from an assembly DLL containing the service, or from a
JSON file that has previously been generated from an assembly DLL (using the ``--output-defs``
flag).

.. note::

   Pass every assembly that declares part of the service. A mod adding an extension member to
   another service's class is generated alongside that service's assembly; see
   :ref:`service-api-extension-members`.

A service that uses a structure from another service, or whose class derives, directly or
through its bases, from a class of another service, also needs the definitions of that service. Pass its JSON file from
``GameData/kRPC`` as another input, e.g. ``KRPC.StdLib.json``. A class whose base class is missing
from the definitions is an error.

Generating client code from an assembly DLL needs the
`.NET 10 runtime <https://dotnet.microsoft.com/download/dotnet/10.0>`_, on Linux or Windows. It also
needs the assemblies the service references, such as the game's. Pass each directory that holds
them with ``--reference-dir``. For Kerbal Space Program this is ``KSP_Data/Managed``, or
``KSP_x64_Data/Managed`` on Windows. Generating from a JSON file needs neither, so it is more
portable.

``krpc-servicedefs`` generates the JSON file from the assemblies, and takes ``--reference-dir`` in
the same way:

.. code-block:: console

   $ krpc-servicedefs --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o LaunchControl.json LaunchControl LaunchControl.dll

The file holds the value of ``KRPC.Services`` for the service, as JSON in the form of
:ref:`http-values`.

Example
-------

The following demonstrates how to generate code for the C++, Python, C#, Java, JavaScript, Go and
Rust clients to interact with the LaunchControl service, given in an example previously.

krpc-clientgen expects to be passed the directory of the game's managed assemblies, the name of
the language to generate, the name of the service (from the :cs:attr:`KRPCService` attribute), a
path to the assembly containing the service and the path to write the generated code to.

C++
^^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o launch_control.hpp cpp LaunchControl LaunchControl.dll

To then use the LaunchControl service from C++, you need to link your code against the C++ client
library, and include `launch_control.hpp`. If the service uses types from another service, pass
``--include`` with the path of that service's header, so that `launch_control.hpp` includes it,
e.g. ``--include=SpaceCenter=krpc/services/space_center.hpp``.

Python
^^^^^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o launch_control.py python LaunchControl LaunchControl.dll

Import ``LaunchControlConnection`` from `launch_control.py`, and connect with it as in
:ref:`python-other-mods`. If the service uses types from a service that does not ship with the
client, pass ``--include`` with the module of that service, e.g. ``--include=Other=other_mod.other``.

C#
^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o LaunchControl.cs csharp LaunchControl LaunchControl.dll

To then use the LaunchControl service from a C# client, you need to reference the `KRPC.Client.dll`
and include `LaunchControl.cs` in your project.

Java
^^^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       --output-defs=LaunchControl.json \
       -o LaunchControl.java java LaunchControl LaunchControl.dll

Compile `LaunchControl.java` against `krpc-java.jar`. The jar that holds the compiled service also
needs the file ``META-INF/services/krpc.client.ClassIndex``. The client finds the service's
classes through it, to decode an object as its own class. Generate it for every service in the
jar, from the definitions ``--output-defs`` wrote:

.. code-block:: console

   $ krpc-clientgen -o krpc.client.ClassIndex \
       java-class-index LaunchControl LaunchControl.json

.. note::

   A single jar of a program and its dependencies has one ``krpc.client.ClassIndex`` file, so
   merge the files of each jar into it, e.g. with the shade plugin's
   ``ServicesResourceTransformer`` or Gradle Shadow's ``mergeServiceFiles()``.

JavaScript
^^^^^^^^^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o LaunchControl.ts js LaunchControl LaunchControl.dll

The JavaScript client builds the service when it connects. `LaunchControl.ts` declares its
classes, and exports its enumerations, structures and exceptions as values. Import the module
before you connect, and the connection uses those values where the server's definitions match.

The module imports the client and the services it ships from the ``@krpc-org/krpc`` package. A
service from another mod needs ``--include`` with the path of its module, e.g.
``--include=OtherMod=./OtherMod.js``. To give the connection the service's types, add it to the
client's ``Services`` interface:

.. code-block:: ts

   import type * as LaunchControl from "./LaunchControl.js";

   declare module "@krpc-org/krpc" {
     interface Services {
       readonly launchControl: LaunchControl.Service;
     }
   }

The module also adds the forms its service and classes take in a :ref:`compiled function
<js-client-compiling-functions>` to the package's ``ServerTypes``, so a function that captures them
is typed once the module is imported.

Go
^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o launchcontrol/launchcontrol.go go LaunchControl LaunchControl.dll
   $ gofmt -w launchcontrol/launchcontrol.go

The output is the package ``launchcontrol``, in a directory of that name in your module. Use it as
the packages of the shipped services, with ``launchcontrol.New(conn)``. The command leaves the
formatting to ``gofmt``.

The package imports the client and the services it ships from ``github.com/krpc/krpc-go``. A
service from another mod needs a package of its own, named as the service in lower case, and
``--include`` with its import path, e.g. ``--include=Other=example.com/mymod/other``.

Rust
^^^^

.. code-block:: console

   $ krpc-clientgen --reference-dir=/path/to/ksp/KSP_Data/Managed \
       -o launch_control.rs rust LaunchControl LaunchControl.dll

Add ``launch_control.rs`` to your crate as a module, with ``mod launch_control;``, and depend on the
``krpc-rust`` crate. A crate that renames its dependency on the client passes the new name with
``--client-module``.

The module names the client's types through its library, ``krpc``. It names the types of a service
the client ships through that service's module, such as ``krpc::space_center``. So the service can
use the types of those services only.
