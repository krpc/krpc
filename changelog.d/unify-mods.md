## server

- Server windows
  - Show the kRPC Problems window when the game is not KSP 1.12.5, the version kRPC is built and
    tested for
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC
  - Remove the Problems window's "Don't show again" button when kRPC is disabled

## experimental/ksa

- Mod
  - Replace the game version pop-up with the kRPC Problems window, which also lists services that
    failed to load, and shows again when the problems change
  - Add "Show problems" to the server window
  - Show the Problems window when kRPC cannot load its services, in place of failing to start
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC
