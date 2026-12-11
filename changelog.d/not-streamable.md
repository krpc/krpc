## server

- Add the `KRPCNotStreamable` attribute, which marks a procedure, method or property that a
  stream cannot call (#1495)
- Report whether a stream can call a procedure, as `NotStreamable` in `KRPC.Services` and in the
  service definitions (#1495)

## service/SpaceCenter

- **Breaking:** Make `SpaceCenter.LaunchVessel`, `LaunchVesselFromVAB`, `LaunchVesselFromSPH`,
  `Load`, `Quickload` and `RevertToLaunch` not streamable (#1495)
- **Breaking:** Make `Editor.LoadVessel` and `Editor.LaunchVessel` not streamable (#1495)

## experimental/ksa

- Mod
  - Add the `KRPCNotStreamable` attribute, which marks a procedure, method or property that a
    stream cannot call (#1495)
  - Report whether a stream can call a procedure, as `NotStreamable` in `KRPC.Services` and in
    the service definitions (#1495)
- Game
  - **Breaking:** Make `KSA.LaunchVehicle` and `KSA.Load` not streamable (#1495)

## tools/krpctools

- Mark the members a stream cannot call in the docs `docgen` generates (#1495)
