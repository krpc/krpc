## server

- Servers and settings
  - **Breaking:** Change the default port of an HTTP server from 50003 to 50002. A saved server
    keeps its port (#1534)
  - Start a new install with an HTTP server on port 50002, besides the TCP/IP and WebSockets
    servers (#1534)

## experimental/ksa

- Mod
  - **Breaking:** Swap the default ports of the HTTP and gRPC servers, to 50002 for HTTP and
    50003 for gRPC. A saved server keeps its port (#1534)
  - Start a new install with an HTTP server on port 50002, besides the TCP/IP and WebSockets
    servers (#1534)
