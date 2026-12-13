.. default-domain:: go
.. highlight:: go

.. go:package:: modsservice
   :no-index:


.. go:package:: modsservice

.. go:type:: Service

   A service whose members require mods.

   Made with ``New(conn)`` in package ``modsservice``.

   .. go:method:: AllMods(ctx context.Context) error

      A procedure that requires two mods.

   
      :Requires: |mod ModA| and |mod ModB|

   .. go:method:: AnyMod(ctx context.Context) error

      A procedure that requires either of two mods.

   
      :Requires: |mod ModA| or |mod ModB|

   .. go:method:: Available(ctx context.Context) (bool, error)

      Whether the mods are installed.

      :Property: Read-only, cannot be set
      :rtype: ``bool``
   

   .. go:method:: OneMod(ctx context.Context) error

      A procedure that requires one mod.

   
      :Requires: |mod ModA|

   .. go:method:: Plain(ctx context.Context) error

      A procedure that requires no mod.

   

   .. go:method:: Tag(ctx context.Context) (string, error)
                  SetTag(ctx context.Context, value string) error

      A property that requires a mod.

      :Property: Can be read or written
      :rtype: ``string``
   
      :Requires: |mod ModB|

   .. go:method:: Trim(ctx context.Context) (string, error)
                  SetTrim(ctx context.Context, value string) error

      A property whose getter and setter require different mods.

      :Property: Can be read or written
      :rtype: ``string``
   
      :Requires: getter: |mod ModA|; setter: |mod ModB|



.. go:type:: Antenna

   A class whose members require a mod.

   .. go:method:: Enabled(ctx context.Context) (bool, error)

      A property that requires a mod.

      :Property: Read-only, cannot be set
      :rtype: ``bool``
   
      :Requires: |mod ModA|


   .. go:method:: Point(ctx context.Context) error

      A method that requires a mod.

   
      :Requires: |mod ModA|


.. go:func:: AntennaFind(ctx context.Context, conn *krpc.Connection) (Antenna, error)

   A static method that requires a mod.

   :rtype: :go:type:`~modsservice.Antenna`
   
   :Requires: |mod ModA|
