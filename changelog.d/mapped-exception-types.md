## client/csharp

- **Breaking:** Throw a class of the `KRPC` service for a standard error, derived from the .NET
  exception. A file using both `System` and `KRPC.Client.Services.KRPC` qualifies the names
  they share

## client/java

- Throw a class of the `KRPC` service for a standard error, extending the Java exception
