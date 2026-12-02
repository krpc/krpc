## experimental/ksa

- Mod
  - Close the connection prompt when its client disconnects
  - Keep the player's answer to the connection prompt when another client connects
  - Keep the info window updating when the system clock goes back
  - Stop adding the default servers back when the player removes every server
  - Ask in the server window whether to retry or use the defaults when `settings.toml` cannot be
    read, such as while a file sync client holds it open
  - Show a failed save of the settings in the server window

- Game
  - Throw an exception when a client removes a drawing object, window or orbit that another
    client added
  - Remove a disconnected client's drawing objects, windows and orbits at the next frame

## server

- Servers and settings
  - Keep the connection prompt open when a server other than its client's stops
