## server

- Stop reloading `settings.cfg` when a window is shown, hidden or moved
- Keep a server's saved settings when its edited settings fail to create a server, and show the
  error under it
- Log an unknown `logLevel` in the settings file to `KSP.log`, and treat a number there as unknown
- Keep a `%` in a server setting as written, in place of reading `%2F` back as `/`
- Keep the info window and the client activity lights updating when the system clock goes back
