## server

- HTTP and WebSockets
  - Refuse a WebSockets upgrade request whose header is over 16 KiB
  - Parse a WebSockets upgrade request with the HTTP server's rules
  - Give the reason for a refused WebSockets upgrade in the body of the response
  - Refuse a request whose header field name is not a token, such as one holding whitespace
  - Close an HTTP connection only when its `Connection` field holds the `close` token
  - Refuse a repeated set element, flags name or dictionary key in an HTTP call
  - Send `100 Continue` for an `Expect` field that lists `100-continue` among other values
  - Answer a WebSockets close frame with a one-byte payload with status 1002
  - Refuse a WebSockets text message at its first frame, with status 1003
  - Read a large WebSockets frame that arrives in many pieces without re-reading it each time

## experimental/ksa

- Mod
  - Refuse a WebSockets upgrade request whose header is over 16 KiB
  - Parse a WebSockets upgrade request with the HTTP server's rules
  - Give the reason for a refused WebSockets upgrade in the body of the response
  - Refuse a request whose header field name is not a token, such as one holding whitespace
  - Close an HTTP connection only when its `Connection` field holds the `close` token
  - Refuse a repeated set element, flags name or dictionary key in an HTTP call
  - Send `100 Continue` for an `Expect` field that lists `100-continue` among other values
  - Answer a WebSockets close frame with a one-byte payload with status 1002
  - Refuse a WebSockets text message at its first frame, with status 1003
  - Read a large WebSockets frame that arrives in many pieces without re-reading it each time
