.. default-domain:: go
.. highlight:: go

.. go:package:: servicea
   :no-index:


.. go:package:: servicea

.. go:type:: Service

   A service whose procedures use another service's enumeration.

   Made with ``New(conn)`` in package ``servicea``.

   .. go:method:: Frob(ctx context.Context, opts ...FrobOption) error

      Defaults to a member of another service's enumeration.

      :param mode: Pass it with ``WithMode``. Defaults to ``serviceb.ModeFast``.
   

   .. go:method:: FrobAll(ctx context.Context, opts ...FrobAllOption) error

      Defaults to a collection containing a member of another service's enumeration.

      :param modes: Pass it with ``WithModes``. Defaults to ``[]serviceb.Mode{serviceb.ModeFast}``.
   

.. go:func:: WithMode(value serviceb.Mode) ModeOption

   Passes an optional argument, in place of its default, to :go:meth:`~servicea.Service.Frob`.

.. go:func:: WithModes(value []serviceb.Mode) ModesOption

   Passes an optional argument, in place of its default, to :go:meth:`~servicea.Service.FrobAll`.
