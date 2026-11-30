## server

- Refuse a connection request over 64 KiB
- Show "Any client" in the server window for a TCP/IP server on address 0.0.0.0
- Keep accepting clients after a client resets as it connects
- Stop a server whose listener fails, in place of showing it running
- Report a local socket path in a directory the game cannot write as a server start error
- Run the requests a client sends just before it closes its connection
- Refuse to create a serial server with an invalid setting, in place of falling back to a default

## experimental/ksa

- Mod
  - Refuse a connection request over 64 KiB
  - Show "Any client" in the server window for a TCP/IP server on address 0.0.0.0
  - Keep accepting clients after a client resets as it connects
  - Stop a server whose listener fails, in place of showing it running
  - Report a local socket path in a directory the game cannot write as a server start error
  - Run the requests a client sends just before it closes its connection
  - Refuse to create a serial server with an invalid setting, in place of falling back to a
    default
