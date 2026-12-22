## [v0.4.0]

- Mod
  - Support KSA v2026.12.7.6067 (#1536)
  - **Breaking:** Move to protocol version 3, so clients and client stubs need kRPC 0.9 (#1459)
  - Rename the mod's assembly to `KRPC.dll`. Delete the old `kRPC` folder before installing (#1453)
  - Build the mod with compiler optimizations, which released builds left off (#1442)
  - Replace the game version pop-up with a kRPC Problems window, which also lists services that
    failed to load, and shows again when the problems change (#1454)
  - Open the server window the first time the game runs with the mod (#1454)

- Servers and settings
  - Start a new install with an HTTP server on port 50002, besides the TCP/IP and WebSockets
    servers (#1534)
  - **Breaking:** Swap the default ports of the HTTP and gRPC servers, to 50002 for HTTP and
    50003 for gRPC. A saved server keeps its port (#1534)
  - Start the servers once the game loads a system, and again when it loads a save (#1454)
  - Accept an IPv6 address for a TCP/IP, WebSockets or HTTP server (#1454)
  - Ask whether to retry or use the defaults when `settings.toml` cannot be read, such as while
    a file sync client holds it open (#1452)
  - Keep a server in `settings.toml` whose protocol is not available, where it was dropped
    (#1431)
  - Stop adding the default servers back when the player removes every server (#1452)
  - Refuse to create a serial server with an invalid setting, in place of falling back to a
    default (#1441)

- Windows
  - Show only the title in the title bar of the kRPC windows, move their view menu to a right
    click, and remove their footer (#1456)
  - Fit the windows and prompts to their content, and wrap error text (#1456)
  - Open the server window to the right of the game's altimeter, and the settings and info
    windows to the right of the open kRPC windows (#1456)
  - Close the connection prompt when its client disconnects, and keep the player's answer when
    another client connects (#1452)
  - Show the client's address when asking to disconnect it, ask about one client at a time, and
    close the prompt once the client leaves (#1454)

- Server window
  - Move the advanced settings to their own window, which the "Settings" button opens (#1456)
  - Open the info and problems windows with the "Info" and "Problems" buttons, in place of the
    "Show info" toggle (#1454, #1456)
  - Reorder the servers by dragging their headers (#1456)
  - Open a new server's edit form when you add it, and remove the server if you cancel the form
    (#1454)
  - Show the error of a setting that is not valid as you type, and disable "Save" until it is
    fixed (#1454)
  - Show the error from starting a server under it, and a failed save of the settings (#1431,
    #1452)
  - Show a server whose protocol is not available, or that failed to create, to be removed
    (#1431)
  - Rename "Start servers" and "Stop servers" to "Start all servers" and "Stop all servers", and
    move the button beside "Add server", below the servers (#1456)
  - Show the start, edit and remove buttons of a server only while it is expanded (#1456)
  - Show the version of kRPC in the window title (#1454)
  - Show "Any client" for a TCP/IP server on address 0.0.0.0 (#1441)
  - List no clients for a JSON over HTTP server (#1431)

- Settings and info windows
  - Rename "Auto-start server" to "Auto-start servers", and "Preset" to "Performance preset"
    (#1456)
  - List the performance presets as "Balanced", "Calls first" and "Game first", and edit the
    settings a preset sets only after choosing "Custom" (#1456)
  - Fix a huge read or write rate in the info window after a server is removed (#1454)
  - Keep the info window updating when the system clock goes back (#1452)

- Connections
  - Run the requests a client sends just before it closes its connection (#1441)
  - Refuse a connection request over 64 KiB (#1441)
  - Keep accepting clients after a client resets as it connects (#1441)
  - Stop a server whose listener fails, in place of showing it running (#1441)
  - Report a local socket path in a directory the game cannot write as a server start error
    (#1441)

- HTTP and WebSockets servers
  - **Breaking:** Return status 409 from a JSON over HTTP server for a call the game state does
    not allow, and 404 for an object that no longer exists, where both were 500 (#1429)
  - **Breaking:** Return an object from a JSON over HTTP server as `{"id", "class"}`, so a
    program reads the object's id from `id` (#1459)
  - Refuse a repeated set element, flags name or dictionary key in an HTTP call (#1440)
  - Refuse a request whose header field name is not a token, such as one holding whitespace
    (#1440)
  - Close an HTTP connection only when its `Connection` field holds the `close` token, and send
    `100 Continue` for an `Expect` field that lists it among other values (#1440)
  - Parse a WebSockets upgrade request with the HTTP server's rules, refuse one whose header is
    over 16 KiB, and give the reason for a refusal in the body of the response (#1440)
  - Refuse a WebSockets text message at its first frame, with status 1003, and a close frame
    with a one-byte payload, with status 1002 (#1440)
  - Read a large WebSockets frame that arrives in many pieces without re-reading it each time
    (#1440)

- gRPC server
  - **Breaking:** Return `FAILED_PRECONDITION` for a call made with no game loaded, and
    `INVALID_ARGUMENT` for a request that leaves out an object argument, where both were
    `UNKNOWN` (#1429)
  - **Breaking:** Return `NOT_FOUND` for an object that no longer exists, where it was `UNKNOWN`
    or `INVALID_ARGUMENT` (#1429, #1537)
  - Fix the game freezing for 30 seconds when the server stops during a call (#1540)

- Protocol and service definitions
  - Send each object as an `Object` message, which names the object's own class when it is not
    the declared class (#1459)
  - **Breaking:** Remove the `STREAM` and `SERVICES` type codes, and add `Event` and
    `ProcedureCall` to `KRPC.TypeCode` (#1488, #1489)
  - **Breaking:** Return a stream id from `KRPC.AddStream` and `KRPC.AddFunctionStream` as a
    `uint64` (#1489)
  - **Breaking:** Add `KRPC.Services`, which returns the service definitions as structures, and
    make `KRPC.GetServices` internal, returning the bytes of a `Services` message (#1488,
    #1489)
  - **Breaking:** Group the members of each service in the `Services` message into procedures,
    properties and the members of each class, and give a class's base as a `Type` (#1489)
  - Report a procedure that may take more than one game update, and whether a stream can call
    it, as `MultiTick` and `NotStreamable` (#1472, #1495)

- Calls and streams
  - Fail only the call that throws an exception type left out of its service, or throws after
    waiting for a later update, in place of the whole request (#1445)
  - Fix the calls of an update running a second time after sending a response fails (#1448)
  - Refuse a stream rate that is negative or not a number (#1447)
  - Fix rate limiting of a stream whose rate was once set close to zero (#1514)

- Server side functions
  - Let a function wait for a procedure that takes several ticks, such as
    `KFS.Computer.ReadGlobal` (#1470)
  - Add `Expression.WaitTicks` and `Expression.WaitUntil` (#1470)
  - Add `Expression.IsInstance`, which tests whether an object is an object of a class (#1459)
  - **Breaking:** Throw `KRPC.UnsupportedSceneException` for a call outside its game scenes,
    which a function can now catch by name (#1508)
  - Fix the errors for a null value in a function, and for an event whose nullable boolean
    function evaluates to null (#1447, #1523)

- Writing services
  - **Breaking:** Return `KRPC.Service.Event` from a procedure that returns an event, in place
    of `Event.Message`, and take a call from a client as a `KRPC.Service.Call` (#1485)
  - **Breaking:** Reject a procedure or structure field that takes or returns a type from
    `KRPC.Service.Messages` (#1445, #1489)
  - **Breaking:** Refuse `KRPCNullable` on a property accessor, and an extension property whose
    getter and setter differ in nullability (#1496)
  - **Deprecated:** Rename the `RequiresMod` attribute to `KRPCRequiresMod` (#1494)
  - Allow `KRPCRequiresMod` on a property accessor, and take the reason for an accessor's
    deprecation from its own `Obsolete` (#1496)
  - Add `GetterGameScene` and `SetterGameScene` to `KRPCProperty`, for an accessor available in
    other game scenes than its property (#1496)
  - Add the `KRPCNotStreamable` attribute, which marks a procedure, method or property that a
    stream cannot call (#1495)
  - Add `Category` to `KRPCException`, which sets the HTTP and gRPC status codes for the
    exception (#1429)
  - Add an API for a mod to add a transport, as a protocol the server window offers (#1433)
  - Allow a structure to contain itself through a list, as a tree does (#1487)
  - Accept a service declared inside a class that is not a service (#1445)
  - Refuse a tuple of more than seven items as a parameter or return type (#1445)

- Service errors
  - Disable only the service that throws an unexpected exception as the services load, in place
    of disabling kRPC (#1454)
  - Leave out only the member with a `KRPCDefaultValue` that cannot be created or CDATA in its
    documentation, in place of failing to load every service (#1445)
  - Resolve a documentation reference to a procedure that shares its name with another method,
    in place of failing to load every service (#1445)
  - Leave out every copy of a class declared more than once in a service, also when one copy
    has an invalid `KRPCProcedureId` (#1445)
  - Name an enumeration, in place of a class, in the error for an enumeration that names its
    service from inside a service (#1445)

- Crew and life support
  - Add `Mission.Steps` and `MissionStep`, to read and edit the steps of a mission plan (#1536)
  - Add setters for the quick plan of a mission, such as `Mission.Destination` and
    `Mission.Stay` (#1536)
  - Add `Mission.ReturnTo`, `Mission.PlanFromHere` and `Mission.CorrectAutomatically` (#1536)
  - Add the delta-V of a mission, of each step and of each stage, such as `Mission.DeltaV`,
    `MissionStep.DeltaV` and `Mission.StageDeltaV` (#1536)
  - Add `Mission.ReturnUT`, when the vehicle came home (#1536)
  - Count `Mission.TimeLeft` and `MissionSupplies` from where the plan starts, and from the real
    arrival, departure and return once they happen (#1536)
  - Give the start body as `Mission.Body` for a low orbit (#1536)

- Engines and mass properties
  - Add `Engine.Cycle`, whether an engine is pressure fed or has a gas generator (#1536)
  - Fix `Engine.ChamberPressure` reporting the gas generator's pressure for a gas generator
    engine (#1536)

- Control and power
  - Add `Vehicle.Comms`, the vehicle's signal to a ground station through the game's comms
    network, and `Body.GroundStations` (#1536)
  - Add `Vehicle.ControlAuthority`, `Part.Antennas` and `Burn.Uploaded` (#1536)
  - Add the comms rules, such as `KSA.SignalRequired` and `KSA.CommsRangeScale` (#1536)
  - Keep the controls clients set on a vehicle without signal, and add `ControlState.NoSignal`
    (#1536)

- Flight and orbits
  - Add `Mission.PlanBurns` and `Mission.CreateBurns`, to plan the burns of a mission as the
    game's mission planner does, and `Burn.MissionStep` (#1536)

- Vehicles and parts
  - Add `Vehicle.ResourceTransfer`, the transfer of propellant between tanks or charge between
    batteries (#1536)
  - Add `Vehicle.Destinations`, `Vehicle.Firsts` and `Kitten.Firsts`, the places in the game's
    destination registry a vehicle is at or visited first (#1536)

- Game
  - **Breaking:** Fail with a timeout error when a kitten does not go on EVA or board in time, a
    launched or duplicated vehicle is not created in time, or a teleport does not place the
    vehicle on its orbit (#1468)
  - **Breaking:** Make `KSA.LaunchVehicle` and `KSA.Load` not streamable (#1495)
  - Fix `KSA.Load` returning without loading a save made in another star system. It now throws
    (#1536)
  - Add the base classes `Drawable`, `Widget`, `Container` and `InputWidget`, which hold the
    members the drawing objects, windows and widgets share (#1537)
  - Throw an exception when a client removes a drawing object, window or orbit that another
    client added (#1452)
  - Remove a disconnected client's drawing objects, windows and orbits at the next frame (#1452)

- Clients
  - Add client stubs for Go and Rust, for the `KSA` and `KFS` services (#1538)

## [v0.3.0]

- Mod
  - **Breaking:** Use the kRPC 0.8 protocol, so clients and client stubs need kRPC 0.8 (#1399)
  - **Breaking:** Rename the server settings in `kRPC/settings.toml`, with one port per server
    (#1399)
  - **Breaking:** Keep the settings in `kRPC/settings.toml` in the game's user folder, so they
    apply to every save and are kept when the mod updates (#1399)
  - Create the settings file with the defaults when it is missing, and replace settings in it
    that are not valid with their defaults (#1399)
  - Run on Apple silicon Macs, including the gRPC and serial servers (#1399)
  - Budget the server's time per frame, and choose the rate control settings from a preset in
    the server window (#1399)
  - Name a server added in the server window "Server", "Server 2" and so on (#1399)
  - Remember which servers are expanded in the server window (#1399)
  - Show the number of connected clients beside each server in the server window (#1399)
  - Add RTS/CTS flow control to serial servers, set in the server window (#1399)
  - Add JSON over HTTP servers to the server window (#1399)
  - Set the origins whose web pages may connect to a WebSockets or HTTP server in the server
    window (#1399)
  - Fix serial servers failing to start on Linux and macOS, with the native serial port library
    not found (#1399)
  - Support KSA v2026.11.16.5901 (#1401)
  - Move the kRPC menu to a `kRPC` item in the game's Mods menu, which opens the server window
    (#1400)
  - Fix every call failing with no vehicle under control, e.g. after the vehicle is destroyed
    (#1407)

- Crew and life support
  - Add life support: the supplies of a vehicle and its habitat zones, how long they last,
    and moving meals and canisters between habitats (#1400)
  - Add `KSA.LifeSupportEnabled` and `KSA.RadiationEnabled` (#1400)
  - Add the condition and cause of death of kittens, and whether a vehicle can be flown (#1400)
  - **Breaking:** Move a kitten in `Seat.Kitten` only within its habitat zone, and refuse an
    incapacitated or retired kitten (#1400)
  - Refuse `Kitten.GoOnEva` for a kitten too weak to go, or without supplies for its suit, and
    add `Kitten.CanGoOnEva` and `Kitten.CanBoard` (#1400)
  - Add the life support of a kitten's suit, and taking and stowing supplies on EVA (#1400)
  - Add `DockingPort.HatchOpen` (#1400)
  - Add `Vehicle.CrewEvents` and `NextCrewEvent`, each kitten's most urgent coming event, as
    the game's crew clock shows them (#1402)
  - Add the time until a kitten's condition worsens, it gets radiation sickness, or it takes a
    lethal dose (#1402)
  - Add the habitat zones linked through closed hatches, and the hatches to open (#1402)
  - Add `Vehicle.Mission`, the mission planned in the editor, with the times of its legs (#1402)
  - Add whether a habitat zone's supplies last the mission, and the kittens planned for each leg
    (#1402)
- Engines and mass properties
  - Add solid rocket motors to `Engine`, with their grain mass, and the chamber pressure of
    every engine (#1402)
  - Add the thrust and specific impulse of an engine at a given pressure, and its maximum
    thrust (#1402)
  - Fix `Engine.Thrust` and `Vehicle.Thrust` to include solid rocket motors, which fire
    whatever the throttle (#1402)
  - Add the dry mass, inertia, RCS torque and accelerations of a vehicle (#1402)
- Control and power
  - Add `Vehicle.ControlState`, the reason a vehicle cannot be flown (#1402)
  - Add the power switch of a probe core: its mode, storm standby and power status (#1402)
  - Add `Part.PowerForecast`, the charge, draw and time left of a part's electrical circuit
    (#1402)
  - Add the radiation dose, health and reboots of a probe core's avionics (#1402)

- Flight and orbits
  - **Breaking:** Return the scale height at sea level from `Body.ScaleHeight` (#1400)
  - Add the air temperature, speed of sound, Mach number and breathable air to `Flight` (#1400)
  - Add the temperature, speed of sound, oxygen fraction and molar mass of an atmosphere to
    `Body` (#1400)
  - Add the depth, submerged portion and buoyant force of a vehicle to `Flight` (#1402)
  - Add the aerodynamic force, torque, lift and drag on a vehicle to `Flight`, and the force at
    another position and velocity (#1402)
  - Add `Orbit.SpeedAt`, `MeanAnomalyAtUT`, `EccentricAnomalyAtUT`, `TrueAnomalyAtRadius`,
    `SemiLatusRectum` and `SpecificAngularMomentum` (#1402)
  - Add creating an orbit from its elements, or from a position and velocity (#1402)
  - Move a burn by setting `Burn.UT`, and add `Burn.BurnVector` and `RemainingBurnVector`
    (#1402)

- Parts
  - Add `KSA.RaycastDistance` and `KSA.RaycastPart`, to find the parts along a ray (#1402)
  - Add `Part.Highlight`, to highlight a part in one of the game's colors (#1402)

- Radiation and space weather
  - Add the radiation shielding of a part, its cover by the vehicle's tanks, and the dose rate
    behind them (#1402)
  - Add the solar wind and radiation storm at a vehicle, and the coronal mass ejections heading
    for it, with their forecast arrival (#1402)
  - Add the geomagnetic storm of a body, and the activity and recent coronal mass ejections of
    a star (#1402)

- kFS
  - Add a `KFS` service, to build, load, start and stop programs on kFS, the game's prototype
    flight software (#1403)
  - Add reading and writing a program's global variables, and its log and trace channels (#1403)
  - Refuse changes to `AutoPilot` while a kFS program controls the vehicle (#1403)

- Game
  - Stop a warp in progress when `KSA.SimulationSpeed` is set (#1402)

- Clients
  - Add stubs and documentation for the JavaScript client (#1399)
  - Add documentation for calling the server over HTTP, with its API reference (#1404)
  - Add a WebSockets server on port 50001 to the default settings, for the JavaScript client
    (#1399)
- Release
  - Move the example scripts out of the release archive, into the tutorials in the
    documentation (#1399)

## [v0.2.0]

- Mod
  - **Breaking:** Rename the mod folder and id from `kRPC.KSA` to `kRPC` (#1205)
  - Support KSA v2026.10.25.5707 (#1205)
  - Show a pop-up listing the RPCs found broken when KSA is not the version kRPC was built
    for (#1206, #1210)
  - Put the `kRPC` mod folder at the top of the release archive, so the Borea mod manager can
    install it (#1205)
  - Add a kRPC menu to the game's menu bar, with a server window and an info window that start
    and stop the server and edit its settings (#1206)
  - Reset the server settings to the defaults when the mod is updated (#1206)
  - Add a gRPC server, with a `.proto` file and an API reference for each service, to
    control the game from any language gRPC supports (#1222)
  - **Breaking:** Use `float` for values that do not need `double` precision, such as
    `Flight.Speed` and `Engine.Thrust` (#1214)

- Vehicles and parts
  - **Breaking:** Return the separated vehicles from `Decoupler.Decouple` and
    `DockingPort.Undock` (#1207)
  - Add the target part, debris, on-rails and structural load to `Vehicle` (#1207)
  - Add `Vehicle.Destroy` and `Vehicle.Recover` (#1213)
  - Add part velocities, and part lists by name and by module (#1207)
  - Add engine gimbals, propellant tanks, fuel links, and the minimum throttle and propellants
    of engines (#1210)
  - Add power, lights, deployable parts and magnetic scoops (#1211)
  - Add kittens, their radiation doses, crew seats and EVA (#1212)
  - **Breaking:** Return `null` from `KSA.ActiveVehicle` while the player controls a kitten on
    EVA (#1212)
  - Add `KSA.VehicleDesigns`, the designs `KSA.LaunchVehicle` can launch (#1213)
  - Fix `KSA.LaunchVehicle` failing in the game's placement code for an EVA kitten, which now
    throws an exception (#1212)

- Flight and orbits
  - Add manual rotation and translation inputs to `Control`, and pulsed thrust (#1207)
  - Add surface directions, the biome and radiation dose rates to `Flight` (#1207, #1211)
  - Add atmosphere, ocean, biome and position queries to `Body` (#1207)
  - Add shape, energy, node and closest approach members to `Orbit` (#1207)
  - Add the time to, position, reference frame and orbit average dose rate of a `Burn` (#1207,
    #1211)
  - Add relative and hybrid reference frames (#1207)
  - **Breaking:** `Burn.Orbit` and `Orbit.NextOrbit` follow the game's current prediction
    (#1209)
  - Fix an edited `Burn` getting a new object (#1209)

- Game
  - Add `KSA.Save`, `KSA.Load` and `KSA.SaveExists` (#1207)
  - Add the camera, screenshots and on-screen messages (#1213)
  - Add `KSA.Debug`, which teleports vehicles, sets their attitude, fills and empties their
    resources, and runs console commands (#1213)
  - Add drawing of lines, shapes and text in the scene (#1215)
  - Add user interface windows, with labels, buttons, toggles, input fields, sliders and
    dropdowns (#1215)
  - Raise `KRPC.ObjectDestroyedException` from a call through an object whose game object is
    gone (#1209)
  - Fix `KRPC.GameStateLoads` not counting save loads (#1209)

## [v0.1.0]

- Add the kRPC server and the `KSA` service for Kitten Space Agency, against the kRPC 0.7.0
  clients (#1190)
