## server

- Servers and settings
  - **Breaking:** Return status 409 from a JSON over HTTP server for a call the game state does
    not allow, and 404 for an object that no longer exists, where both were 500 (#1429)
- Writing services
  - Add `Category` to `KRPCException`, which sets the HTTP status code for the exception (#1429)

## experimental/ksa

- Mod
  - **Breaking:** Return status 409 from a JSON over HTTP server for a call the game state does
    not allow, and 404 for an object that no longer exists, where both were 500 (#1429)
  - **Breaking:** Return `FAILED_PRECONDITION` from the gRPC server for a call made with no game
    loaded, and `NOT_FOUND` for an object that no longer exists, where both were `UNKNOWN` (#1429)
  - **Breaking:** Return `INVALID_ARGUMENT` from the gRPC server for a request that leaves out
    an object argument, where it was `UNKNOWN` (#1429)
  - Add `Category` to `KRPCException`, which sets the HTTP and gRPC status codes for the
    exception (#1429)
