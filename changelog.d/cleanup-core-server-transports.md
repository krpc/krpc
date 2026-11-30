## server

- Refuse a connection request over 64 KiB (#1441)
- Show "Any client" in the server window for a TCP/IP server on address 0.0.0.0 (#1441)
- Keep accepting clients after a client resets as it connects (#1441)
- Stop a server whose listener fails, in place of showing it running (#1441)
- Report a local socket path in a directory the game cannot write as a server start error (#1441)
- Run the requests a client sends just before it closes its connection (#1441)
- Refuse to create a serial server with an invalid setting, in place of falling back to a default (#1441)

## experimental/ksa

- Mod
  - Refuse a connection request over 64 KiB (#1441)
  - Show "Any client" in the server window for a TCP/IP server on address 0.0.0.0 (#1441)
  - Keep accepting clients after a client resets as it connects (#1441)
  - Stop a server whose listener fails, in place of showing it running (#1441)
  - Report a local socket path in a directory the game cannot write as a server start error (#1441)
  - Run the requests a client sends just before it closes its connection (#1441)
  - Refuse to create a serial server with an invalid setting, in place of falling back to a
    default (#1441)
