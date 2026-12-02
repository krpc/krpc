## server

- Stop reloading `settings.cfg` when a window is shown, hidden or moved (#1451)
- Keep a server's saved settings when its edited settings fail to create a server, and show the
  error under it (#1451)
- Log an unknown `logLevel` in the settings file to `KSP.log`, and treat a number there as unknown
  (#1451)
- Keep a `%` in a server setting as written, in place of reading `%2F` back as `/` (#1451)
- Keep the info window and the client activity lights updating when the system clock goes back
  (#1451)
