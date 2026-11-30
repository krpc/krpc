## server

- HTTP and WebSockets
  - Refuse a WebSockets upgrade request whose header is over 16 KiB (#1440)
  - Parse a WebSockets upgrade request with the HTTP server's rules (#1440)
  - Give the reason for a refused WebSockets upgrade in the body of the response (#1440)
  - Refuse a request whose header field name is not a token, such as one holding whitespace (#1440)
  - Close an HTTP connection only when its `Connection` field holds the `close` token (#1440)
  - Refuse a repeated set element, flags name or dictionary key in an HTTP call (#1440)
  - Send `100 Continue` for an `Expect` field that lists `100-continue` among other values (#1440)
  - Answer a WebSockets close frame with a one-byte payload with status 1002 (#1440)
  - Refuse a WebSockets text message at its first frame, with status 1003 (#1440)
  - Read a large WebSockets frame that arrives in many pieces without re-reading it each time (#1440)

## experimental/ksa

- Mod
  - Refuse a WebSockets upgrade request whose header is over 16 KiB (#1440)
  - Parse a WebSockets upgrade request with the HTTP server's rules (#1440)
  - Give the reason for a refused WebSockets upgrade in the body of the response (#1440)
  - Refuse a request whose header field name is not a token, such as one holding whitespace (#1440)
  - Close an HTTP connection only when its `Connection` field holds the `close` token (#1440)
  - Refuse a repeated set element, flags name or dictionary key in an HTTP call (#1440)
  - Send `100 Continue` for an `Expect` field that lists `100-continue` among other values (#1440)
  - Answer a WebSockets close frame with a one-byte payload with status 1002 (#1440)
  - Refuse a WebSockets text message at its first frame, with status 1003 (#1440)
  - Read a large WebSockets frame that arrives in many pieces without re-reading it each time (#1440)
