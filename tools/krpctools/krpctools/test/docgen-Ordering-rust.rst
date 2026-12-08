.. default-domain:: rust
.. highlight:: rust

.. rust:module:: krpc::service_a


.. rust:struct:: ServiceA

   A service whose procedures use another service's enumeration.

   Made with ``ServiceA::new(&conn)``. A member also has a ``_call`` form, for
   :ref:`async code <rust-client-async>` and :ref:`streams <rust-client-streams>`, and a
   ``_call_template`` form for :ref:`server side functions <rust-client-functions>`.

   .. rust:fn:: frob(&self, mode: Option<krpc::service_b::Mode>) -> krpc::Result<()>

      Defaults to a member of another service's enumeration.

      :param mode: Defaults to ``krpc::service_b::Mode::Fast``, which ``None`` passes.
   

   .. rust:fn:: frob_all(&self, modes: Option<&[krpc::service_b::Mode]>) -> krpc::Result<()>

      Defaults to a collection containing a member of another service's enumeration.

      :param modes: Defaults to ``[krpc::service_b::Mode::Fast]``, which ``None`` passes.
