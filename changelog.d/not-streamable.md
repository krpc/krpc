## experimental/ksa

- Mod
  - Add the `KRPCNotStreamable` attribute, which marks a procedure, method or property that a
    stream cannot call (#1495)
  - Report whether a stream can call a procedure, as `NotStreamable` in `KRPC.Services` and in
    the service definitions (#1495)
- Game
  - **Breaking:** Make `KSA.LaunchVehicle` and `KSA.Load` not streamable (#1495)
