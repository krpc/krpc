.. default-domain:: cs
.. highlight:: csharp

.. namespace:: KRPC.Client.Services.ModsService


.. class:: ModsService

   A service whose members require mods.

   .. function:: void AllMods()

      A procedure that requires two mods.


   
      :Requires: |mod ModA| and |mod ModB|

   .. function:: void AnyMod()

      A procedure that requires either of two mods.


   
      :Requires: |mod ModA| or |mod ModB|

   .. property:: bool Available { get; }

      Whether the mods are installed.

   

   .. function:: void OneMod()

      A procedure that requires one mod.


   
      :Requires: |mod ModA|

   .. function:: void Plain()

      A procedure that requires no mod.


   

   .. property:: string Tag { get; set; }

      A property that requires a mod.

   
      :Requires: |mod ModB|

   .. property:: string Trim { get; set; }

      A property whose getter and setter require different mods.

   
      :Requires: getter: |mod ModA|; setter: |mod ModB|



.. class:: Antenna

   A class whose members require a mod.

   .. property:: bool Enabled { get; }

      A property that requires a mod.

   
      :Requires: |mod ModA|

   .. function:: static Antenna Find(IConnection connection)

      A static method that requires a mod.


   
      :Requires: |mod ModA|

   .. function:: void Point()

      A method that requires a mod.


   
      :Requires: |mod ModA|
