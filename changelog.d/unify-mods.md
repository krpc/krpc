## experimental/ksa

- Mod
  - Replace the game version pop-up with the kRPC Problems window, which also lists services that
    failed to load, and shows again when the problems change
  - Add "Problems" to the server window
  - Show the Problems window when kRPC cannot load its services, in place of failing to start
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC
  - Open the server window the first time the game runs with the mod
  - Start the servers once the game loads a system, and again when it loads a save
  - Accept an IPv6 address for a TCP/IP, WebSockets or HTTP server

- Server window
  - Show the version of kRPC in the window title
  - Label a server's address
  - Open a new server's edit form when you add it, and remove the server if you cancel the form
  - Show the unit of a number setting after its field
  - Show the error of a setting that is not valid under its field as you type, and disable "Save"
    until it is fixed
  - Limit each field to the length of its setting
  - Mark a setting that is not valid in red
  - Name the client's address when asking to disconnect it
  - Ask to disconnect one client at a time
  - Close the prompt to disconnect a client once the client leaves

- Info window
  - Fix a huge read or write rate after a server is removed
  - Show "1 MB" in place of "1024 KB"
