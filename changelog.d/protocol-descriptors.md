## server

- Servers and settings
  - Keep a server in `settings.cfg` whose protocol is not available, where it became a TCP/IP
    server (#1431)
- Server windows
  - Show a server whose protocol is not available, or that failed to create, to be removed (#1431)
  - Show the error from starting a server under it, including on auto-start (#1431)

## experimental/ksa

- Mod
  - Keep a server in `settings.toml` whose protocol is not available, where it was dropped (#1431)
  - Show a server whose protocol is not available, or that failed to create, in the server
    window, to be removed (#1431)
  - Show the error from starting a server under it in the server window, including on
    auto-start (#1431)
  - List no clients for a JSON over HTTP server in the server window (#1431)
