.. default-domain:: c
.. highlight:: c




A service whose members require mods.


.. function:: krpc_error_t krpc_ModsService_AllMods(krpc_connection_t connection)

   A procedure that requires two mods.


   
   :Requires: |mod ModA| and |mod ModB|




.. function:: krpc_error_t krpc_ModsService_AnyMod(krpc_connection_t connection)

   A procedure that requires either of two mods.


   
   :Requires: |mod ModA| or |mod ModB|




.. function:: krpc_error_t krpc_ModsService_Available(krpc_connection_t connection, bool * returnValue)

   Whether the mods are installed.

   




.. function:: krpc_error_t krpc_ModsService_OneMod(krpc_connection_t connection)

   A procedure that requires one mod.


   
   :Requires: |mod ModA|




.. function:: krpc_error_t krpc_ModsService_Plain(krpc_connection_t connection)

   A procedure that requires no mod.


   




.. function:: krpc_error_t krpc_ModsService_Tag(krpc_connection_t connection, krpc_string_t * returnValue)
.. function:: krpc_error_t krpc_ModsService_set_Tag(krpc_connection_t connection, krpc_string_t value)

   A property that requires a mod.

   
   :Requires: |mod ModB|




.. function:: krpc_error_t krpc_ModsService_Trim(krpc_connection_t connection, krpc_string_t * returnValue)
.. function:: krpc_error_t krpc_ModsService_set_Trim(krpc_connection_t connection, krpc_string_t value)

   A property whose getter and setter require different mods.

   
   :Requires: getter: |mod ModA|; setter: |mod ModB|





.. type:: krpc_ModsService_Antenna_t

   A class whose members require a mod.

   .. macro:: KRPC_CLASS_MODSSERVICE_ANTENNA

      The service and class ids of the class, for :func:`krpc_KRPC_Type_ClassTypeById`.

   .. function:: krpc_error_t krpc_ModsService_Antenna_Enabled(krpc_connection_t connection, bool * returnValue, krpc_ModsService_Antenna_t instance)

      A property that requires a mod.

   
      :Requires: |mod ModA|

   .. function:: krpc_error_t krpc_ModsService_Antenna_Find(krpc_connection_t connection, krpc_ModsService_Antenna_t * returnValue)

      A static method that requires a mod.


   
      :Requires: |mod ModA|

   .. function:: krpc_error_t krpc_ModsService_Antenna_Point(krpc_connection_t connection, krpc_ModsService_Antenna_t instance)

      A method that requires a mod.


   
      :Requires: |mod ModA|
