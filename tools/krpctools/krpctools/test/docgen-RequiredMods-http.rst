.. default-domain:: http
.. highlight:: json




.. _http-ModsService:

A service whose members require mods.


.. http:post:: /mods-service/all-mods

   A procedure that requires two mods.


   :Requires: |mod ModA| and |mod ModB|





.. http:post:: /mods-service/any-mod

   A procedure that requires either of two mods.


   :Requires: |mod ModA| or |mod ModB|





.. http:get:: /mods-service/available

   Whether the mods are installed.


   :resjson bool value:




.. http:post:: /mods-service/one-mod

   A procedure that requires one mod.


   :Requires: |mod ModA|





.. http:post:: /mods-service/plain

   A procedure that requires no mod.







.. http:get:: /mods-service/tag

   A property that requires a mod.


   :resjson string value:
   :Requires: |mod ModB|

.. http:put:: /mods-service/tag

   A property that requires a mod.


   :reqjson string value: The new value.
   :Requires: |mod ModB|




.. http:get:: /mods-service/trim

   A property whose getter and setter require different mods.


   :resjson string value:
   :Requires: |mod ModA|

.. http:put:: /mods-service/trim

   A property whose getter and setter require different mods.


   :reqjson string value: The new value.
   :Requires: |mod ModB|





.. _http-ModsService.Antenna:

.. rubric:: Antenna

A class whose members require a mod.

A ``Antenna`` object is returned as ``{"id": ..., "class": ...}``, its identifier and the name
of its own class. An argument is that object or the identifier alone. A path that acts on an
object takes the identifier as ``(id)``.


.. http:get:: /mods-service/antenna/(id)/enabled

   A property that requires a mod.


   :param id: The identifier of the :ref:`Antenna <http-ModsService.Antenna>` object.

   :resjson bool value:
   :Requires: |mod ModA|




.. http:post:: /mods-service/antenna/find

   A static method that requires a mod.


   :resjson ModsService.Antenna value:
   :Requires: |mod ModA|





.. http:post:: /mods-service/antenna/(id)/point

   A method that requires a mod.


   :param id: The identifier of the :ref:`Antenna <http-ModsService.Antenna>` object.

   :Requires: |mod ModA|
