Remote Procedure Calls for Kerbal Space Program
===============================================

kRPC lets you control Kerbal Space Program from scripts running outside the game. A server
inside the game exposes the game's API, and client libraries call it from Python, C#, C++, C,
Java, Lua, JavaScript, Go and Rust. Other languages can call it over HTTP, given an HTTP
library. It also supports Ferram Aerospace Research, Kerbal Alarm Clock, Infernal Robotics and
other popular mods.

This script launches the active vessel straight up, then cuts the engines once it reaches
an altitude of 10 km:

.. tabs::

   .. group-tab:: Python

      .. literalinclude:: /scripts/index/Launch.py
         :language: python

   .. group-tab:: C#

      .. literalinclude:: /scripts/index/Launch.cs
         :language: csharp

   .. group-tab:: C++

      .. literalinclude:: /scripts/index/Launch.cpp
         :language: cpp

   .. group-tab:: C

      .. literalinclude:: /scripts/index/Launch.c
         :language: c

   .. group-tab:: Java

      .. literalinclude:: /scripts/index/Launch.java
         :language: java

   .. group-tab:: Lua

      .. literalinclude:: /scripts/index/Launch.lua
         :language: lua

   .. group-tab:: JavaScript

      .. literalinclude:: /scripts/index/Launch.js
         :language: javascript

   .. group-tab:: Go

      .. literalinclude:: /scripts/index/Launch.go
         :language: go
         :end-before: // The value of a call, exiting on an error

   .. group-tab:: Rust

      .. literalinclude:: /scripts/index/Launch.rs
         :language: rust

   .. group-tab:: HTTP

      .. literalinclude:: /scripts/index/LaunchHTTP.py
         :language: python

.. grid:: 1 2 3 3
   :gutter: 3

   .. grid-item-card:: :fas:`rocket` Getting Started
      :link: getting-started
      :link-type: doc

      Install the server plugin, install a client and run your first script.

   .. grid-item-card:: :fas:`graduation-cap` Tutorials
      :link: tutorials
      :link-type: doc

      Complete scripts that launch into orbit, land, dock and draw in the game.

   .. grid-item-card:: :fas:`book` User Guides
      :link: user-guide
      :link-type: doc

      How kRPC and the game behave: parts, scenes, time warp, reference frames, streams and more.

   .. grid-item-card:: :fas:`code` Clients
      :link: clients
      :link-type: doc

      The guide and API reference for each client library.

   .. grid-item-card:: :fas:`screwdriver-wrench` Developer Guide
      :link: developer-guide
      :link-type: doc

      Write your own services, implement the protocol, or build kRPC from source.

   .. grid-item-card:: :fas:`clock-rotate-left` Changelog
      :link: changelog
      :link-type: doc

      The changes in each release of kRPC.

Clients
-------

.. include:: client-cards.inc

.. toctree::
   :hidden:

   getting-started
   tutorials
   user-guide
   clients
   developer-guide
   changelog
