## client/csharp

- Connections
  - **Breaking:** Give `ConnectionException.Status` and `Reason` the client's own
    `ConnectionStatus` and `DisconnectReason` enumerations (#1484)

- Services and types
  - Hide the API that generated code calls, such as `Connection.Invoke`, `Encoder` and
    `Decoder`, from IntelliSense (#1484)

## client/java

- Connections
  - **Breaking:** Give `ConnectionException.getStatus` and `getReason` the client's own
    `ConnectionStatus` and `DisconnectReason` enumerations (#1484)
