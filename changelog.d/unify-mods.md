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

- Server window
  - Add a "Cancel" button to the edit form
  - Type a manual address in its own row
  - Open a new server's edit form when you add it, and remove the server if you cancel the form
  - Expand a server's row when you edit it
  - Clear a server's errors when you edit it
  - Keep the open edits, the errors and the advanced settings across scene changes
  - Show the error of a setting that is not valid under its field as you type, and disable "Save"
    until it is fixed
  - Accept only digits in a number setting
  - Rename "Show advanced settings" to "Advanced settings"
  - Rename "Pause the server when the game pauses" to "Pause the server with the game"
  - Show a connection prompt that is still open again after a scene change
  - Close the prompt to disconnect a client once the client leaves
  - Show errors in red

- Info window
  - Fix a huge read or write rate after a server is removed
  - Show "1 MB" in place of "1024 KB"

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

- Server window
  - Show the version of kRPC in the window title
  - Label a server's address
  - Move "Show info" out of "Advanced settings"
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

## service/SpaceCenter

- Crew
  - Make `CrewMember.EVA` throw at once with the reason when the game fails to spawn the kerbal
