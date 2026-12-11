.. default-domain:: py
.. highlight:: py

.. currentmodule:: ModsService


.. module:: ModsService

A service whose members require mods.


.. staticmethod:: all_mods()

   A procedure that requires two mods.

   
   :Requires: |mod ModA| and |mod ModB|




.. staticmethod:: any_mod()

   A procedure that requires either of two mods.

   
   :Requires: |mod ModA| or |mod ModB|




.. attribute:: available

   Whether the mods are installed.

   :Attribute: Read-only, cannot be set
   :rtype: bool
   




.. staticmethod:: one_mod()

   A procedure that requires one mod.

   
   :Requires: |mod ModA|




.. staticmethod:: plain()

   A procedure that requires no mod.

   




.. attribute:: tag

   A property that requires a mod.

   :Attribute: Can be read or written
   :rtype: str
   
   :Requires: |mod ModB|




.. attribute:: trim

   A property whose getter and setter require different mods.

   :Attribute: Can be read or written
   :rtype: str
   
   :Requires: getter: |mod ModA|; setter: |mod ModB|





.. class:: Antenna

   A class whose members require a mod.

   .. attribute:: enabled

      A property that requires a mod.

      :Attribute: Read-only, cannot be set
      :rtype: bool
   
      :Requires: |mod ModA|

   .. staticmethod:: find()

      A static method that requires a mod.

      :rtype: :class:`Antenna`
   
      :Requires: |mod ModA|

   .. method:: point()

      A method that requires a mod.

   
      :Requires: |mod ModA|
