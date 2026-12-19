.. _service-api-attributes:

Attributes
==========

The following `C# attributes <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ can be used
to add functionality to the kRPC server.

.. cs:attribute:: KRPCService (string Name, uint Id = 0, KRPC.Service.GameScene GameScene = KRPC.Service.GameScene.Inherit)

   :parameters:

    * **Name** -- Optional name for the service. If omitted, the service name is set to the name of
      the class this attribute is applied to.

    * **Id** -- Optional integer identifier for the service, used by clients that call procedures
      by id rather than by name. If omitted or set to 0, an identifier is generated from a hash of
      the service name. Identifiers 1 to 255 are reserved for the services that ship with kRPC.
      Set it only to resolve a clash with another service.

    * **GameScene** -- The game scenes in which the services procedures are available. Unset, the
      service's procedures are available in all game scenes, and its classes take their game
      scenes from further up the class hierarchy. See :ref:`service-api-availability`.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a static
   class, to indicate that all methods, properties and classes declared within it are part of the
   the same service. The name of the service is set to the name of the class, or -- if present --
   the ``Name`` parameter. One class declares each service. Service names are unique, compared
   case-insensitively.

   The type to which this attribute is applied must satisfy the following criteria:

   * The type must be a class.

   * The class must be ``public static``.

   * The name of the class, or the ``Name`` parameter if specified, must be a valid :ref:`kRPC
     identifier <service-api-identifiers>`.

   * The class must not be declared within another class that has the :cs:attr:`KRPCService`
     attribute. Nesting of services is not permitted.

   Services are configured to be available in specific :ref:`game scenes <service-api-game-scenes>`
   via the ``GameScene`` parameter. If the ``GameScene`` parameter is not specified, the service's
   procedures are available in any scene. If a procedure is called when the service is not
   available, it will throw an exception.

   **Examples**

   * Declare a service called ``EVA``:

     .. literalinclude:: /scripts/extending/attributes/ServiceAttribute.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

   * Declare a service called ``MyEVAService`` (different to the name of the class):

     .. literalinclude:: /scripts/extending/attributes/ServiceName.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

   * Declare a service called ``FlightTools`` that is only available during the ``Flight`` game
     scene:

     .. literalinclude:: /scripts/extending/attributes/ServiceGameScene.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

.. cs:attribute:: KRPCProcedure (bool Nullable = false, KRPC.Service.GameScene GameScene = KRPC.Service.GameScene.Inherit, uint Id = 0)

   :parameters:

    * **Nullable** -- Whether the return value of the procedure can be null. Defaults to false.

    * **GameScene** -- The game scenes in which the procedure is available. Defaults to inherit this
      setting from the service the procedure is defined in.

    * **Id** -- Optional integer identifier for the procedure, used by clients that call
      procedures by id. If omitted or set to 0, an identifier is generated from a hash of the
      procedure name. Set it only to resolve a clash with another procedure in the service.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to static
   methods, to add them to the server as procedures.

   The method to which this attribute is applied must satisfy the following criteria:

   * The method must be ``public static``.

   * The name of the method must be a valid :ref:`kRPC identifier <service-api-identifiers>`,
     unique in its scope.

   * The method must be declared inside a class that is a :cs:attr:`KRPCService`.

   * The parameter types and return type must be :ref:`types that kRPC knows how to serialize
     <service-api-serializable-types>`.

   * Parameters can have default arguments.

   If the procedure might return a null value, the ``Nullable`` parameter of the attribute must be
   set to true. A parameter that may be ``null`` must likewise be made nullable. See
   :ref:`service-api-null-values`.

   **Example**

   The following defines a service called ``EVA`` with a ``PlantFlag`` procedure that takes a name
   and an optional description, and returns a ``Flag`` object.

   .. literalinclude:: /scripts/extending/attributes/PlantFlag.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

   This can be called from a python client as follows:

   .. literalinclude:: /scripts/extending/attributes/PlantFlag.py
      :language: python
      :start-after: [docs]
      :end-before: [/docs]

.. cs:attribute:: KRPCClass (string Service, KRPC.Service.GameScene GameScene = KRPC.Service.GameScene.Inherit, uint Id = 0)

   :parameters:

    * **Service** -- Optional name of the service to add this class to. If omitted, the class is
      added to the service that contains its definition.

    * **GameScene** -- The game scenes in which the class' methods and properties are
      available. Defaults to inherit this setting through the class hierarchy, as
      :ref:`service-api-availability` describes.

    * **Id** -- Optional integer identifier for the class. If omitted or set to 0, an identifier
      is generated from a hash of the class name. The classes, enumerations, structures and
      exceptions of a service share one set of identifiers. Set it only to resolve a clash with
      another type of the service.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to
   non-static classes. It adds the class to the server, so that references to instances of the class
   can be passed between client and server.

   The classes, enumerations, structures and exceptions of a service have unique names, compared
   case-insensitively. Their names also differ from the name of the service, ignoring case.

   A :cs:attr:`KRPCClass` must be part of a service, just like a
   :cs:attr:`KRPCProcedure`. However, it would be restrictive if the class had to be declared as
   a nested class inside a class with the :cs:attr:`KRPCService` attribute. Therefore, a
   :cs:attr:`KRPCClass` can be declared outside of any service if it has the ``Service``
   parameter set to the name of the service that it is part of. That service must be declared by a
   :cs:attr:`KRPCService`.

   A class' methods and properties can be configured to be available in specific :ref:`game scenes
   <service-api-game-scenes>` via the ``GameScene`` parameter on the class. If the ``GameScene``
   parameter is not specified, the class takes the game scenes of its base classes and services,
   as :ref:`service-api-availability` describes. Individual class methods and properties can
   override this setting.

   The class to which this attribute is applied must satisfy the following criteria:

   * The class must be ``public`` and *not* ``static``.

   * The name of the class must be a valid :ref:`kRPC identifier <service-api-identifiers>`.

   * The class must either be declared inside a class that is a :cs:attr:`KRPCService`, or have
     its ``Service`` parameter set to the name of the service it is part of.

   * The class must not be generic.

   **Examples**

   * Declare a class called ``Flag`` in the ``EVA`` service:

     .. literalinclude:: /scripts/extending/attributes/NestedClass.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

   * Declare a class called ``Flag``, without nesting the class definition in a service class:

     .. literalinclude:: /scripts/extending/attributes/ClassAttribute.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

   .. _service-api-inheritance:

   **Inheritance**

   A :cs:attr:`KRPCClass` derived from another :cs:attr:`KRPCClass` is a subclass of it in the
   clients. Here ``Flag`` derives from ``Marker``:

   .. literalinclude:: /scripts/extending/attributes/Inheritance.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

   The base of a class is its nearest base class that is a :cs:attr:`KRPCClass`, and may belong to
   another service. That service cannot derive classes from the class's own service, as each
   client builds a base's service first. ``Marker_get_Label`` accepts a ``Flag``. A member of a base class called on a
   ``Flag`` takes the game scenes and mods of ``Flag``, as :ref:`service-api-availability`
   describes.

   Each class also has a procedure for every member it inherits, such as ``Flag_get_Label``. A base
   class that is not a :cs:attr:`KRPCClass` adds its members to each derived class this way only.

   A derived class cannot override or hide a member of its base class, as clients call that member
   through the base class. ``Describe`` varies by class through ``Kind``, which is not exposed. A
   static method cannot share its name with a static method of a base class. An extension member
   of a base class cannot share its name with a member of a derived class.

   ``KRPC.Utils.Equatable`` objects are equal only when they have the same runtime class. An
   object of a derived class and one of its base class for the same game object are then separate
   objects in the clients.

.. cs:attribute:: KRPCMethod (bool Nullable = false, KRPC.Service.GameScene GameScene = KRPC.Service.GameScene.Inherit, uint Id = 0)

   :parameters:

    * **Nullable** -- Whether the return value of the procedure can be null. Defaults to false.

    * **GameScene** -- The game scenes in which the method is available. Defaults to inherit this
      setting from the class of the object it is called on. See :ref:`service-api-availability`.

    * **Id** -- Optional integer identifier for the method, as for :cs:attr:`KRPCProcedure`. On a
      method that a subclass inherits, it applies only to the class that declares the method. See
      :cs:attr:`KRPCProcedureId`.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to methods
   inside a :cs:attr:`KRPCClass`. This allows a client to call methods on an instance, or static
   methods in the class. It can also be applied to a C# extension method, adding a method to a
   class belonging to another service; see :ref:`service-api-extension-members`.

   The method to which this attribute is applied must satisfy the following criteria:

   * The method must be ``public``.

   * The name of the method must be a valid :ref:`kRPC identifier <service-api-identifiers>`,
     unique in its scope.

   * The method must be declared in a :cs:attr:`KRPCClass`, or be a ``public static`` extension
     method of one.

   * The parameter types and return type must be :ref:`types that kRPC can serialize
     <service-api-serializable-types>`.

   * Parameters can have default arguments.

   If the method might return a null value, the ``Nullable`` parameter of the attribute must be set
   to true. A parameter that may be ``null`` must likewise be made nullable. See
   :ref:`service-api-null-values`.

   **Example**

   Declare a ``Remove`` method in the ``Flag`` class:

   .. literalinclude:: /scripts/extending/attributes/ClassMethod.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

.. cs:attribute:: KRPCProperty (bool Nullable = false, KRPC.Service.GameScene GameScene = KRPC.Service.GameScene.Inherit, KRPC.Service.GameScene GetterGameScene = KRPC.Service.GameScene.Inherit, KRPC.Service.GameScene SetterGameScene = KRPC.Service.GameScene.Inherit, uint GetterId = 0, uint SetterId = 0)

   :parameters:

    * **Nullable** -- Whether the property can be null. This makes both the getter's return value
      and the setter's argument nullable, and on a field of a :cs:attr:`KRPCStruct` it makes
      the field nullable. Defaults to false.

    * **GameScene** -- The game scenes in which the property is available. Defaults to inherit
      this setting from the class of the object it is called on. See
      :ref:`service-api-availability`.

    * **GetterGameScene**, **SetterGameScene** -- The game scenes in which the getter or the
      setter is available, in place of **GameScene**. See :ref:`service-api-property-accessors`.
      Each can only be set if the property has that getter or setter. The method of an
      extension property and a field of a :cs:attr:`KRPCStruct` set neither.

    * **GetterId**, **SetterId** -- Optional integer identifiers for the getter and the setter,
      as for :cs:attr:`KRPCProcedure`, and applying only to the class that declares the property.
      Each can only be set if the property has that getter or setter. A field of a
      :cs:attr:`KRPCStruct` sets neither.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to class
   properties, and comes in three flavors:

   1. Applied to static properties in a :cs:attr:`KRPCService`. In this case, the property must
      satisfy the following criteria:

      * Must be ``public static`` and have at least one publicly accessible getter or setter.

      * The name of the property must be a valid :ref:`kRPC identifier <service-api-identifiers>`,
        unique in its scope.

      * Must be declared inside a :cs:attr:`KRPCService`.

   2. Applied to non-static properties in a :cs:attr:`KRPCClass`. In this case, the property
      must satisfy the following criteria:

      * Must be ``public`` and *not* ``static``, and have at least one publicly accessible getter or
        setter.

      * The name of the property must be a valid :ref:`kRPC identifier <service-api-identifiers>`,
        unique in its scope.

      * Must be declared inside a :cs:attr:`KRPCClass`.

   3. Applied to a ``public static`` extension method of a :cs:attr:`KRPCClass`, adding a
      property to a class belonging to another service. C# has no extension properties, so the
      getter and setter are a pair of methods; see :ref:`service-api-extension-members`.

   If the property getter might return a null value, or the setter should accept ``null``, the
   ``Nullable`` parameter of the attribute must be set to true. A ``null`` write to a property that
   is not nullable fails with an error. See :ref:`service-api-null-values`.

   **Examples**

   * Applied to a static property in a service:

     .. literalinclude:: /scripts/extending/attributes/ServiceProperty.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

     This property can be accessed from a python client as follows:

     .. literalinclude:: /scripts/extending/attributes/ServiceProperty.py
        :language: python
        :start-after: [docs]
        :end-before: [/docs]

   * Applied to a non-static property in a class:

     .. literalinclude:: /scripts/extending/attributes/ClassProperty.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

.. cs:attribute:: KRPCPropertySetter (string Property)

   :parameters:

    * **Property** -- The name of the property. Pass it with ``nameof`` so the compiler checks it.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a
   method that sets a :cs:attr:`KRPCProperty` over several ticks. The method must satisfy the
   following criteria:

   * Must be ``public``, and ``static`` if and only if the property is.

   * Must take one parameter, of the property's type, and return an ``Operation``.

   * Must be declared in the same class as the property, which has no setter of its own.

   See :ref:`service-api-multi-tick` for an example.

.. cs:attribute:: KRPCProcedureId (string Member, uint Id = 0, uint GetterId = 0, uint SetterId = 0)

   :parameters:

    * **Member** -- The name of the inherited method or property. Pass it with ``nameof`` so the
      compiler checks it.

    * **Id** -- The integer identifier for a method.

    * **GetterId**, **SetterId** -- The integer identifiers for the getter and the setter of a
      property.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a
   :cs:attr:`KRPCClass`. It sets the ids of a member the class inherits from a base class, as
   :cs:attr:`KRPCMethod` and :cs:attr:`KRPCProperty` do for a member the class declares. It can be
   applied once per member.

   **Example**

   The ``Flag`` class inherits the ``Label`` property, and sets the id of its getter:

   .. literalinclude:: /scripts/extending/attributes/ProcedureId.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

   An id set on a member of ``Marker`` applies only to the ``Marker`` procedure. A base class that is
   not a :cs:attr:`KRPCClass` sets no ids, on its members or with this attribute.

.. cs:attribute:: KRPCEnum (string Service, uint Id = 0)

   :parameters:

    * **Service** -- Optional name of the service to add this enum to. If omitted, the enum is added
      to the service that contains its definition.

    * **Id** -- Optional integer identifier for the enumeration, as for :cs:attr:`KRPCClass`.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to
   enumeration types. It adds the enumeration and its permissible values to the server. This
   attribute works similarly to :cs:attr:`KRPCClass`, but is applied to enumeration types.

   A :cs:attr:`KRPCEnum` must be part of a service, just like a
   :cs:attr:`KRPCClass`. Similarly, a :cs:attr:`KRPCEnum` can be declared outside of a
   service if it has its ``Service`` parameter set to the name of the service that it is part of.

   The enumeration type to which this attribute is applied must satisfy the following criteria:

   * The enumeration must be ``public``.

   * The name of the enumeration must be a valid :ref:`kRPC identifier <service-api-identifiers>`.

   * The names of its values must follow the :ref:`identifier rules <service-api-identifiers>`, and
     be unique in the enumeration.

   * The enumeration must either be declared inside a :cs:attr:`KRPCService`, or have it's
     ``Service`` parameter set to the name of the service it is part of.

   * The `underlying C# type
     <https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/enum>`_ must be an
     ``int``.

   An enumeration with ``[Flags]`` is a *flags enumeration*, whose values a client can combine. A
   value of it is any number holding no bit outside the union of the values it declares. It must
   also satisfy the following criteria:

   * It declares a value of 0, such as ``None``.

   * Each value is 0, a single bit, or a union of single bits the enumeration declares.

   * No value is negative.

   **Examples**

   * Declare an enumeration type with two values:

     .. literalinclude:: /scripts/extending/attributes/Enumeration.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

     This can be used from a python client as follows:

     .. literalinclude:: /scripts/extending/attributes/Enumeration.py
        :language: python
        :start-after: [docs]
        :end-before: [/docs]

   * Declare a flags enumeration, whose ``All`` value is the union of the others:

     .. literalinclude:: /scripts/extending/attributes/FlagsEnumeration.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

.. cs:attribute:: KRPCStruct (string Service, uint Id = 0)

   :parameters:

    * **Service** -- Optional name of the service to add this structure to. If omitted, the
      structure is added to the service that contains its definition.

    * **Id** -- Optional integer identifier for the structure, as for :cs:attr:`KRPCClass`.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a
   ``struct``. It adds the structure and its fields to the server. A structure is a compound value
   with named fields. Its value is sent to the client in full, where a class sends a reference to
   an object held on the server.

   The fields of the structure are its ``public`` instance properties that are annotated with
   :cs:attr:`KRPCProperty` and have both a getter and a setter, in the order they are declared.
   An unannotated property is invisible to a client.

   A :cs:attr:`KRPCStruct` must be part of a service, just like a
   :cs:attr:`KRPCClass`. Similarly, a :cs:attr:`KRPCStruct` can be declared outside of a
   service if it has its ``Service`` parameter set to the name of the service that it is part of.

   The struct type to which this attribute is applied must satisfy the following criteria:

   * The struct must be ``public`` and must not be generic.

   * The name of the struct must be a valid :ref:`kRPC identifier <service-api-identifiers>`.

   * The struct must either be declared inside a :cs:attr:`KRPCService`, or have its ``Service``
     parameter set to the name of the service it is part of.

   * It must have at least one field, and the type of every field must be a :ref:`serializable type
     <service-api-serializable-types>`.

   * A field must not restrict the game scenes it is available in, so the ``GameScene`` parameter
     of its :cs:attr:`KRPCProperty` attribute must not be set.

   * A field may be nullable. See :ref:`service-api-null-values`.

   * The structure may contain itself only through a list. On each path from the structure back
     to itself, a list holds a structure as its element type, or through lists only, as in
     ``IList<Node>`` or ``IList<IList<Node>>``. A tuple or a dictionary may hold that list. A
     list can be empty, so a value is finite. A path with no such list is an error.

   Fields may only be **appended** to a structure. A structure's value is sent as the values of its
   fields in order, so reordering them, removing one, or changing the type of one breaks clients
   generated against the previous definition.

   **Choosing between a structure and a class.** A structure sends the values of all of its fields
   in a single procedure call. Use one for compound data whose fields are almost always wanted
   together, such as a position and a velocity. Use a :cs:attr:`KRPCClass` for something with
   mutable state, or whose members are expensive enough to read one at a time.

   **Examples**

   * Declare a structure with three fields:

     .. literalinclude:: /scripts/extending/attributes/Structure.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

     This can be used from a python client as follows:

     .. literalinclude:: /scripts/extending/attributes/Structure.py
        :language: python
        :start-after: [docs]
        :end-before: [/docs]

   * Declare a structure with two nullable fields:

     .. literalinclude:: /scripts/extending/attributes/NullableStructure.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

     A reference-typed field is made nullable by the ``Nullable`` parameter of its
     :cs:attr:`KRPCProperty` attribute. A field whose type is ``Nullable<T>`` needs no
     annotation.

.. cs:attribute:: KRPCException (string Service, Type MappedException, uint Id = 0, KRPC.Service.ErrorCategory Category = KRPC.Service.ErrorCategory.Internal)

   :parameters:

    * **Service** -- Optional name of the service to add this enum to. If omitted, the enum is added
      to the service that contains its definition.
    * **MappedException** -- Optional type of an exception to map to this exception. For example,
      can be used to map a built-in C# exception type onto this kRPC exception type.
    * **Id** -- Optional integer identifier for the exception, as for :cs:attr:`KRPCClass`.
    * **Category** -- Optional kind of error, which sets the status code that a
      :doc:`JSON over HTTP </http>` server returns for it. Defaults to
      :cs:value:`KRPC.Service.ErrorCategory.Internal`.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to
   an exception class type.

   A :cs:attr:`KRPCException` must be part of a service, just like a
   :cs:attr:`KRPCClass`. Similarly, a :cs:attr:`KRPCException` can be declared outside of a
   service if it has its ``Service`` parameter set to the name of the service that it is part of.

   The class type to which this attribute is applied must satisfy the following criteria:

   * The class must be ``public``.

   * The name of the class must be a valid :ref:`kRPC identifier <service-api-identifiers>`.

   * The class must either be declared inside a :cs:attr:`KRPCService`, or have it's ``Service``
     parameter set to the name of the service it is part of.

.. cs:enum:: KRPC.Service.ErrorCategory

   .. cs:enumerator:: Internal

      Any error not in another category, with status 500. This is the default.

   .. cs:enumerator:: InvalidArgument

      An argument the procedure rejects, with status 400.

   .. cs:enumerator:: FailedPrecondition

      A call the current game state does not allow, with status 409.

   .. cs:enumerator:: NotFound

      A service, procedure or object that does not exist, with status 404.

.. cs:attribute:: KRPCDefaultValue (Type ValueConstructor)

   :parameters:

    * **ValueConstructor** -- Type of a static class with a ``Create`` method that returns an
      instance of the default value.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ can be applied to a
   kRPC procedure/class method parameter. It provides a workaround to set the default value of a
   parameter to a non-compile time constant. Ordinarily, C# only allows compile time constants
   to be used as the values of default arguments.

   The ``ValueConstructor`` parameter is the type of a static class that contains a static method,
   called ``Create``. When invoked, this method should return the default value.

   Note: If you just want to set the default value to a compile time constant, use the C#
   syntax. kRPC will detect the default values and use them.

   **Examples**

   * Set the default value to a list:

     .. literalinclude:: /scripts/extending/attributes/DefaultValue.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

   * Set the default value to a compile time constant, which does not require the
     ``KRPCDefaultValue`` attribute:

     .. literalinclude:: /scripts/extending/attributes/DefaultConstant.lib.cs
        :language: csharp
        :start-after: [docs]
        :end-before: [/docs]
        :dedent:

.. cs:attribute:: KRPCNullable (params KRPC.Service.Attributes.Position[] Path)

   :parameters:

    * **Path** -- Optional positions to step through to reach the nullable one, outermost first.
      An empty path, the usual case, is the value itself.

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a
   kRPC procedure or class method parameter to indicate that the parameter is permitted to be
   ``null``. It can be applied to a parameter of any serializable type, not only class types.
   Applied to a method it marks the return value instead. Applied to a property it marks both
   the getter's return value and the setter's argument, as ``Nullable`` on
   :cs:attr:`KRPCProperty` does. A property's accessors and its :cs:attr:`KRPCPropertySetter`
   method share the property's nullability, and do not take the attribute themselves. See
   :ref:`service-api-property-accessors`.

   The server enforces nullability: a call that passes ``null`` for a parameter that is not
   nullable fails with an error. A parameter is nullable if it is marked with ``KRPCNullable``,
   is assigned a default value of ``null``, or has a ``Nullable<T>`` type. See
   :ref:`service-api-null-values`.

   **Example**

   .. literalinclude:: /scripts/extending/attributes/NullableParameter.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

.. cs:attribute:: KRPCNotStreamable

   This `attribute <https://msdn.microsoft.com/en-us/library/aa287992.aspx>`_ is applied to a
   kRPC procedure, class method or property that a stream cannot call. It is for a member whose
   repeated call would break the game, such as a scene load:

   .. literalinclude:: /scripts/extending/attributes/NotStreamable.lib.cs
      :language: csharp
      :start-after: [docs]
      :end-before: [/docs]
      :dedent:

   Applied to a property it marks both accessors. Applied to one accessor, to a
   :cs:attr:`KRPCPropertySetter` method or to an extension property's method, it marks that
   accessor alone.

   Adding a stream of the member fails with an error. The service definitions mark it
   ``not_streamable``, and the API reference shows it. A server side function can still call it.

   A ``KRPCNotStreamable`` on any other member is an :ref:`error <service-api-errors>`.

.. _service-api-property-accessors:

Property Accessors
------------------

The getter and the setter of a property are separate procedures, and each takes its own settings.
A setting that both take is written once, on the property. A setting for one accessor goes on that
accessor:

.. literalinclude:: /scripts/extending/attributes/PropertyAccessors.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

``Depth`` is available in flight, to get and to set. A stream can get it, but cannot set it.
``Label`` can be read only in flight, and set in every game scene.

Each setting is written in one of these forms. An accessor's own setting applies in place of the
property's:

.. list-table::
   :header-rows: 1

   * - Setting
     - Both accessors
     - One accessor
   * - Game scenes
     - **GameScene** on :cs:attr:`KRPCProperty`
     - **GetterGameScene** or **SetterGameScene** on :cs:attr:`KRPCProperty`
   * - Mods
     - :cs:attr:`KRPCRequiresMod` on the property
     - :cs:attr:`KRPCRequiresMod` on the accessor
   * - Deprecation
     - ``Obsolete`` on the property
     - ``Obsolete`` on the accessor
   * - Not streamable
     - :cs:attr:`KRPCNotStreamable` on the property
     - :cs:attr:`KRPCNotStreamable` on the accessor
   * - Ids
     - None, as each accessor is its own procedure
     - **GetterId** or **SetterId** on :cs:attr:`KRPCProperty`
   * - Nullability
     - **Nullable** on :cs:attr:`KRPCProperty`, or :cs:attr:`KRPCNullable` on the property
     - None, as the getter's return value and the setter's argument share one type. The
       attribute on an accessor is an error

A :cs:attr:`KRPCPropertySetter` method is the property's setter, and takes the setter's attributes
on itself. Each method of an :ref:`extension property <service-api-extension-members>` is one
accessor, and sets its game scenes with **GameScene**.

.. _service-api-availability:

Game Scenes and Required Mods
-----------------------------

A member's :ref:`game scenes <service-api-game-scenes>` and :cs:attr:`KRPCRequiresMod` mods come
from the nearest attribute that sets them. Here ``Beacon`` is available in flight, and ``Buoy``
and ``Stake`` derive from it:

.. literalinclude:: /scripts/extending/attributes/Availability.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

``Label`` is available in flight, and ``Describe`` in every scene, which it sets itself. ``Buoy``
sets nothing, so its members take ``Beacon``'s scenes: ``Depth``, and ``Label`` on a ``Buoy``, are
available in flight. ``Stake`` belongs to ``Survey``, which sets the editor, so ``Label`` on a
``Stake`` is available in the editor.

The server finds the setting by walking outward from the member, and stops at the first attribute
that sets it:

#. The member's own attribute. For a property accessor, its own setting comes first, then the
   property's. See :ref:`service-api-property-accessors`.

#. For an :ref:`extension member <service-api-extension-members>`, the static class that declares
   it.

#. The class of the object the member is called on, then each of its base classes, while they
   belong to the same service. A base class that is not a :cs:attr:`KRPCClass` counts too.

#. That service.

#. If the base classes continue into another service, its classes and then that service, and so
   on up.

#. With no attribute found, every game scene and no mods.

The class of the object is the nearest :cs:attr:`KRPCClass` of the object's type, which the clients
see. A member called on a ``Stake`` starts at ``Stake``, whichever class declares it, and the
procedure ``Beacon_get_Label`` and the copy ``Stake_get_Label`` agree. A static method or a
service procedure starts at the class or service that declares it.

Game scenes and mods take the same walk, separately. A class that sets one takes the other from
further out. A class that sets mods replaces those of its base classes. List the base classes'
mods as well where its members need them.

A :cs:attr:`KRPCRequiresMod` that the walk never reads is an error, which the server reports when
it loads the service. On a class it takes effect only on a service, a :cs:attr:`KRPCClass`, a base
class of one, or a static class of extension members. On a method or property it takes effect only
on a member with :cs:attr:`KRPCProcedure`, :cs:attr:`KRPCMethod` or :cs:attr:`KRPCProperty`, an
accessor of a :cs:attr:`KRPCProperty`, or a :cs:attr:`KRPCPropertySetter` method.

.. _service-api-nullable-positions:

Nullable Positions
------------------

Giving :cs:attr:`KRPCNullable` a path marks a position nested inside a value, rather than the
value itself. Each step names a position of the type the step before it reached, outermost first:

.. literalinclude:: /scripts/extending/attributes/NullablePositions.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

Without the ``using static`` each position is written ``Position.Element``, as ``GameScene``
already is on :cs:attr:`KRPCProcedure`.

A path step that names no position of the type it is applied to is an error, which the server
reports when it loads the service. A dictionary key and a set element have no name here, and so
cannot be made nullable. The positions are:

.. cs:enum:: KRPC.Service.Attributes.Position

   .. cs:enumerator:: Element

      The element of a list.

   .. cs:enumerator:: Value

      The value of a dictionary.

   .. cs:enumerator:: Item1

      The first item of a tuple. ``Item2`` to ``Item7`` name the ones after it.

The attribute may be applied more than once, for a type with several nullable positions:

.. literalinclude:: /scripts/extending/attributes/NullablePositionsRepeated.lib.cs
   :language: csharp
   :start-after: [docs]
   :end-before: [/docs]
   :dedent:

A nested position whose type is ``Nullable<T>`` needs no attribute, exactly as a parameter of that
type does. ``IList<int?>``, ``IDictionary<string, double?>`` and ``Tuple<int?, string>`` are all
nullable at the position ``Nullable<T>`` marks.

A path that reaches a value-typed position is an error. An ``int``, an ``enum`` and a structure
hold a null only as ``Nullable<T>``, so ``IList<int>`` must be written ``IList<int?>``.
