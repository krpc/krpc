## client/cpp

- Server side functions
  - **Breaking:** Return a `CallTemplate` from the `_call_template` functions, in place of the
    `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call<T>` and `CallTemplate` derive, in
    `KRPC::Expression::call` and `call_with_arguments`. `Call<T>` no longer converts to the
    message (#1486)

## client/csharp

- Server side functions
  - **Breaking:** Return a `Call` from `Connection.GetCall` and `GetSetCall`, and a
    `CallTemplate` from `GetCallTemplate` and `GetSetCallTemplate`, in place of the
    `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call` and `CallTemplate` derive, in
    `KRPC.Expression.Call` and `CallWithArguments` (#1486)
