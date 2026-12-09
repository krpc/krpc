## client/csharp

- Connections
  - **Breaking:** Give `ConnectionException.Status` and `Reason` the client's own
    `ConnectionStatus` and `DisconnectReason` enumerations (#1484)

## client/java

- Connections
  - **Breaking:** Give `ConnectionException.getStatus` and `getReason` the client's own
    `ConnectionStatus` and `DisconnectReason` enumerations (#1484)
