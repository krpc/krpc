## server

- Accept a service declared inside a class that is not a service
- Name an enumeration, in place of a class, in the error for an enumeration that names its
  service from inside a service
- Refuse a parameter or return type from `KRPC.Service.Messages` that the server cannot send
- Refuse a tuple of more than seven items as a parameter or return type
- Leave out a procedure whose `KRPCDefaultValue` cannot be created, in place of failing to load
  every service
- Resolve a documentation reference to a procedure that shares its name with another method,
  in place of failing to load every service
- Report CDATA in the documentation of a member as an error in that member, in place of failing
  to load every service
- Fail only the call that throws an exception type left out of its service, in place of the
  whole request
- Fail only the call that throws after waiting for a later update, in place of the whole
  request
- Leave out every copy of a class declared more than once in a service, also when one copy has
  an invalid `KRPCProcedureId`

## experimental/ksa

- Mod
  - Accept a service declared inside a class that is not a service
  - Name an enumeration, in place of a class, in the error for an enumeration that names its
    service from inside a service
  - Refuse a parameter or return type from `KRPC.Service.Messages` that the server cannot send
  - Refuse a tuple of more than seven items as a parameter or return type
  - Leave out a procedure whose `KRPCDefaultValue` cannot be created, in place of failing to load
    every service
  - Resolve a documentation reference to a procedure that shares its name with another method,
    in place of failing to load every service
  - Report CDATA in the documentation of a member as an error in that member, in place of failing
    to load every service
  - Fail only the call that throws an exception type left out of its service, in place of the
    whole request
  - Fail only the call that throws after waiting for a later update, in place of the whole
    request
  - Leave out every copy of a class declared more than once in a service, also when one copy has
    an invalid `KRPCProcedureId`
