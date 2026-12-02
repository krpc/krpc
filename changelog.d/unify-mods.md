## server

- Server windows
  - Show the kRPC Problems window when the game is not KSP 1.12.5, the version kRPC is built and
    tested for
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC
  - Remove the Problems window's "Don't show again" button when kRPC is disabled

- Servers and settings
  - **Breaking:** Replace the `logLevel` setting in `settings.cfg` with `debugLogging`, which the
    "Debug logging" option sets
  - Fix a server whose id in `settings.cfg` is not valid stopping the settings from loading
  - Leave out a server with no protocol in `settings.cfg`, with a warning in the log
  - Name a server with no name in `settings.cfg` "Server N"
  - Use the default for a setting in `settings.cfg` that is not valid, with a warning in the log
  - Start the servers when a game starts, a save loads or a flight reverts, and leave a server
    stopped by hand stopped across scene changes
  - Keep a server's start error in the server window across scene changes
  - Accept an IPv6 address for a TCP/IP, WebSockets or HTTP server

## experimental/ksa

- Mod
  - Replace the game version pop-up with the kRPC Problems window, which also lists services that
    failed to load, and shows again when the problems change
  - Add "Show problems" to the server window
  - Show the Problems window when kRPC cannot load its services, in place of failing to start
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC
  - Open the server window the first time the game runs with the mod
  - Start the servers once the game loads a system, and again when it loads a save
  - Accept an IPv6 address for a TCP/IP, WebSockets or HTTP server
