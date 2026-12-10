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

## client/java

- Server side functions
  - **Breaking:** Return a `Call` from `Connection.getCall`, and a `CallTemplate` from
    `getCallTemplate`, in place of the `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call` and `CallTemplate` extend, in
    `KRPC.Expression.call` and `callWithArguments` (#1486)

## client/js

- Server side functions
  - **Breaking:** Return a `Call` from `Connection.getCall`, and a `CallTemplate` from
    `getCallTemplate`, in place of the `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call` and `CallTemplate` extend, in
    `KRPC.Expression.call` and `callWithArguments` (#1486)

## client/python

- Server side functions
  - **Breaking:** Return a `Call` from `Connection.get_call`, and a `CallTemplate` from
    `get_call_template`, in place of the `ProcedureCall` message (#1486)
  - **Breaking:** Take a `Procedure`, which `Call` and `CallTemplate` derive from, in
    `KRPC.Expression.call` and `call_with_arguments` (#1486)

## client/lua

- Server side functions
  - **Breaking:** Return a `krpc.Call` from `Connection:get_call`, and a `krpc.CallTemplate`
    from `get_call_template`, in place of the `ProcedureCall` message table (#1486)
  - **Breaking:** Take a `krpc.Procedure`, which `Call` and `CallTemplate` derive from, in
    `KRPC.Expression.call` and `call_with_arguments` (#1486)
