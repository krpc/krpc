.. default-domain:: cpp
.. highlight:: cpp

.. namespace:: krpc::services::ModsService


.. namespace:: krpc::services
.. class:: ModsService : public krpc::RemoteService

   A service whose members require mods.

   .. function:: ModsService(krpc::Connection& connection)

      Construct an instance of this service.

   .. function:: void all_mods()

      A procedure that requires two mods.


   
      :Requires: |mod ModA| and |mod ModB|

   .. function:: void any_mod()

      A procedure that requires either of two mods.


   
      :Requires: |mod ModA| or |mod ModB|

   .. function:: bool available()

      Whether the mods are installed.

   

   .. function:: void one_mod()

      A procedure that requires one mod.


   
      :Requires: |mod ModA|

   .. function:: void plain()

      A procedure that requires no mod.


   

   .. function:: std::string tag()
   .. function:: void set_tag(std::string value)

      A property that requires a mod.

   
      :Requires: |mod ModB|

   .. function:: std::string trim()
   .. function:: void set_trim(std::string value)

      A property whose getter and setter require different mods.

   
      :Requires: getter: |mod ModA|; setter: |mod ModB|



.. class:: Antenna

   A class whose members require a mod.

   .. function:: bool enabled()

      A property that requires a mod.

   
      :Requires: |mod ModA|

   .. function:: static Antenna find(krpc::Connection& connection)

      A static method that requires a mod.


   
      :Requires: |mod ModA|

   .. function:: void point()

      A method that requires a mod.


   
      :Requires: |mod ModA|
