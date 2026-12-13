.. default-domain:: rust
.. highlight:: rust

.. rust:module:: krpc::mods_service


.. rust:struct:: ModsService

   A service whose members require mods.

   Made with ``ModsService::new(&conn)``. A member also has a ``_call`` form, for
   :ref:`async code <rust-client-async>` and :ref:`streams <rust-client-streams>`, and a
   ``_call_template`` form for :ref:`server side functions <rust-client-functions>`.

   .. rust:fn:: all_mods(&self) -> krpc::Result<()>

      A procedure that requires two mods.

   
      :Requires: |mod ModA| and |mod ModB|

   .. rust:fn:: any_mod(&self) -> krpc::Result<()>

      A procedure that requires either of two mods.

   
      :Requires: |mod ModA| or |mod ModB|

   .. rust:fn:: available(&self) -> krpc::Result<bool>

      Whether the mods are installed.

      :Property: Read-only, cannot be set
   

   .. rust:fn:: one_mod(&self) -> krpc::Result<()>

      A procedure that requires one mod.

   
      :Requires: |mod ModA|

   .. rust:fn:: plain(&self) -> krpc::Result<()>

      A procedure that requires no mod.

   

   .. rust:fn:: tag(&self) -> krpc::Result<String>
              set_tag(&self, value: &str) -> krpc::Result<()>

      A property that requires a mod.

      :Property: Can be read or written
   
      :Requires: |mod ModB|

   .. rust:fn:: trim(&self) -> krpc::Result<String>
              set_trim(&self, value: &str) -> krpc::Result<()>

      A property whose getter and setter require different mods.

      :Property: Can be read or written
   
      :Requires: getter: |mod ModA|; setter: |mod ModB|



.. rust:struct:: Antenna

   A class whose members require a mod.

   .. rust:fn:: enabled(&self) -> krpc::Result<bool>

      A property that requires a mod.

      :Property: Read-only, cannot be set
   
      :Requires: |mod ModA|

   .. rust:fn:: find(connection: &krpc::Connection) -> krpc::Result<Antenna>

      A static method that requires a mod.

   
      :Requires: |mod ModA|

   .. rust:fn:: point(&self) -> krpc::Result<()>

      A method that requires a mod.

   
      :Requires: |mod ModA|
