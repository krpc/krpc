.. default-domain:: js
.. highlight:: js

.. module:: ModsService
   :no-index:


.. module:: ModsService

A service whose members require mods.


.. function:: allMods()

   A procedure that requires two mods.

   
   :Requires: |mod ModA| and |mod ModB|




.. function:: anyMod()

   A procedure that requires either of two mods.

   
   :Requires: |mod ModA| or |mod ModB|




.. function:: getAvailable()

   Whether the mods are installed.

   :Property: Read-only, cannot be set
   :rtype: ``boolean``
   




.. function:: oneMod()

   A procedure that requires one mod.

   
   :Requires: |mod ModA|




.. function:: plain()

   A procedure that requires no mod.

   




.. function:: getTag()
              setTag(value)

   A property that requires a mod.

   :Property: Can be read or written
   :rtype: ``string``
   
   :Requires: |mod ModB|




.. function:: getTrim()
              setTrim(value)

   A property whose getter and setter require different mods.

   :Property: Can be read or written
   :rtype: ``string``
   
   :Requires: getter: |mod ModA|; setter: |mod ModB|





.. class:: Antenna

   A class whose members require a mod.

   .. method:: getEnabled()

      A property that requires a mod.

      :Property: Read-only, cannot be set
      :rtype: ``boolean``
   
      :Requires: |mod ModA|

   .. function:: find()

      A static method that requires a mod.

      :rtype: :class:`ModsService.Antenna`
   
      :Requires: |mod ModA|

   .. method:: point()

      A method that requires a mod.

   
      :Requires: |mod ModA|
