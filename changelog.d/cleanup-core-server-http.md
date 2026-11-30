## server

- HTTP and WebSockets
  - Refuse a WebSockets upgrade request whose header is over 16 KiB
  - Parse a WebSockets upgrade request with the HTTP server's rules
  - Give the reason for a refused WebSockets upgrade in the body of the response
  - Close an HTTP connection only when its `Connection` field holds the `close` token

## experimental/ksa

- Mod
  - Refuse a WebSockets upgrade request whose header is over 16 KiB
  - Parse a WebSockets upgrade request with the HTTP server's rules
  - Give the reason for a refused WebSockets upgrade in the body of the response
  - Close an HTTP connection only when its `Connection` field holds the `close` token
