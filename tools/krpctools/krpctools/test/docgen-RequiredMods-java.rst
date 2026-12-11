.. default-domain:: java
.. highlight:: java

.. package:: krpc.client.services.ModsService


.. type:: public class ModsService

   A service whose members require mods.

   .. method:: void allMods()

      A procedure that requires two mods.

   
      :Requires: |mod ModA| and |mod ModB|

   .. method:: void anyMod()

      A procedure that requires either of two mods.

   
      :Requires: |mod ModA| or |mod ModB|

   .. method:: boolean getAvailable()


      Whether the mods are installed.

   

   .. method:: void oneMod()

      A procedure that requires one mod.

   
      :Requires: |mod ModA|

   .. method:: void plain()

      A procedure that requires no mod.

   

   .. method:: String getTag()

   .. method:: void setTag(String value)

      A property that requires a mod.

   
      :Requires: |mod ModB|

   .. method:: String getTrim()

   .. method:: void setTrim(String value)

      A property whose getter and setter require different mods.

   
      :Requires: getter: |mod ModA|; setter: |mod ModB|



.. type:: public class Antenna

   A class whose members require a mod.

   .. method:: boolean getEnabled()


      A property that requires a mod.

   
      :Requires: |mod ModA|

   .. method:: static Antenna find(Connection connection)

      A static method that requires a mod.

   
      :Requires: |mod ModA|

   .. method:: void point()

      A method that requires a mod.

   
      :Requires: |mod ModA|
