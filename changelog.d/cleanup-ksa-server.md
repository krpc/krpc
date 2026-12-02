## experimental/ksa

- Mod
  - Close the connection prompt when its client disconnects (#1452)
  - Keep the player's answer to the connection prompt when another client connects (#1452)
  - Keep the info window updating when the system clock goes back (#1452)
  - Stop adding the default servers back when the player removes every server (#1452)
  - Ask in the server window whether to retry or use the defaults when `settings.toml` cannot be
    read, such as while a file sync client holds it open (#1452)
  - Show a failed save of the settings in the server window (#1452)

- Game
  - Throw an exception when a client removes a drawing object, window or orbit that another
    client added (#1452)
  - Remove a disconnected client's drawing objects, windows and orbits at the next frame (#1452)

## server

- Servers and settings
  - Keep the connection prompt open when a server other than its client's stops (#1452)
