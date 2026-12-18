Getting Started
===============

This guide sets up the kRPC for KSA server, and runs a Python script that reads telemetry from
the game.

The Server Mod
--------------

Installation
^^^^^^^^^^^^

The server is a code mod, which runs in the game through StarMap, the KSA code mod loader.
The simplest way to install it is with the `Borea <https://github.com/KSAModding/Borea>`_ mod
manager. Borea installs StarMap and the mod, and launches the game through StarMap.

To install the mod by hand:

1. Install `StarMap <https://github.com/StarMapLoader/StarMap/releases>`_
   @STARMAP_VERSION@.
2. Copy the ``kRPC`` folder from the release archive into the KSA mods folder,
   ``<Documents>/My Games/Kitten Space Agency/mods``. Delete any existing
   ``kRPC`` folder there first.
3. Enable the mod in ``<Documents>/My Games/Kitten Space Agency/manifest.toml``:

   .. code-block:: toml

      [[mods]]
      id = "kRPC"
      enabled = true

4. Launch the game through StarMap.

The servers start once the game loads a system. They listen on ``127.0.0.1``, with TCP/IP on
port 50000, WebSockets on port 50001 and HTTP on port 50003, and accept every connection.

Problems
^^^^^^^^

kRPC for KSA @VERSION@ is built and tested for KSA @KSA_VERSION@, and may run on other versions.
On another version, the kRPC Problems window opens as the game starts. It lists the RPCs that use
game code missing from the running game, or that rely on a patch to the game that failed, and
any service that failed to load. It also lists other game code that the mod cannot use, such as a
patch that failed, with what the mod loses without it. An RPC that uses missing code throws an exception when called,
and one that relies on a failed patch may not take effect. Other RPCs may still behave
differently, as the check finds only missing code.

**Hide** hides the window until the problems change, such as when the game updates.
**Problems** in the server window opens it again.

Configuration
^^^^^^^^^^^^^

**Mods > kRPC** in the game's menu bar opens the server window, which also opens the first time
the game runs with kRPC. The server window shows each server's address and connected clients,
and edits its protocol, address and ports. Drag a server's header to move it up or down the list.
For a WebSockets or HTTP server, **Origins** lists the other sites whose web pages may connect, as
the `WebSockets protocol page
<https://krpc.github.io/krpc/@KRPC_VERSION@/communication-protocols/websockets.html#web-pages>`_
and the :ref:`HTTP page <ksa-http-origins>` describe. **Settings** opens the window of connection
and rate control settings, and **Info** opens the server info window. The kRPC documentation
describes the `rate control settings
<https://krpc.github.io/krpc/@KRPC_VERSION@/user-guide/server-performance.html#settings>`_ in
more detail.

Right-click a kRPC window for its view menu. **Detached** moves the window out of the game's
window, such as onto another screen.

Set the address to **Any** to accept connections from other machines.

The servers run while the game has a system loaded, and start once it loads one, unless
**Auto-start servers** in **Settings** is off. Loading a save starts them again.

The window saves its settings to ``<Documents>/My Games/Kitten Space Agency/kRPC/settings.toml``,
beside the game's own settings. They apply to every save, and are kept when you update the mod.
Delete the file to restore the default settings.

When the file cannot be read, such as while a file sync client holds it open, the server window
opens in place of starting the servers. **Retry** reads the file again, and **Use defaults**
copies it to ``settings.toml.bak``, when it can, and replaces it with the default settings.

The Python Client
-----------------

Installation
^^^^^^^^^^^^

Install the kRPC Python client from PyPI:

.. code-block:: bash

   pip install krpc==@KRPC_VERSION@

Your First Script
^^^^^^^^^^^^^^^^^

This script connects to the game, and prints the bodies of the system and the active vehicle:

.. literalinclude:: /scripts/getting-started/telemetry.py
   :language: python
   :start-at: conn = krpc.connect
   :end-at: print(f"Active vehicle

The complete script, :download:`telemetry.py
</scripts/getting-started/telemetry.py>`, goes on to print the vehicle's altitude, apoapsis and attitude once a
second.

Next Steps
----------

* The :doc:`tutorials` walk through complete scripts, from :doc:`tutorials/launch-into-orbit`
  to planning and executing burns.
* The :doc:`user-guide` describe how the server and the game behave, from reference frames to
  the auto-pilot. They cover running code in the game using :doc:`server side functions
  </user-guide/server-side-functions>`, the :doc:`timing </user-guide/timing>` of calls, and
  the :doc:`lifetime </user-guide/object-lifetime>` of the objects the server returns.
* The :doc:`clients` pages cover installing and using each client language, with its API
  reference.
