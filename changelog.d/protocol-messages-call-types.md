## client/cpp

- Server side functions
  - **Breaking:** Return a `CallTemplate` from the `_call_template` functions, in place of the
    `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call<T>` and `CallTemplate` derive, in
    `KRPC::Expression::call` and `call_with_arguments`. `Call<T>` no longer converts to the
    message (#1486)
