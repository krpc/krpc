## server

- Writing services
  - **Breaking:** Write a procedure that takes several ticks as an `Operation`, an iterator of
    steps the server runs, in place of throwing `YieldException` (#1468)
  - Write a property getter that takes several ticks as an `Operation<T>` (#1468)
  - Add `KRPCPropertySetter`, for a property setter that takes several ticks (#1468)
  - Run the `finally` blocks of an operation when its client disconnects (#1468)
- Streams and events
  - Advance a stream of a call that takes several ticks in every update, whatever the stream's
    rate (#1468)
- Server side functions
  - **Breaking:** Refuse an event or function stream that calls a procedure that takes several
    ticks, such as setting `SpaceCenter.Camera.Mode` or reading `SpaceCenter.Stage.DeltaV`, when
    it is built (#1468)

## service/SpaceCenter

- Stop the time warp of `WarpTo` when its client disconnects (#1468)
- **Breaking:** Fail with a timeout error when a kerbal does not board, leave the vessel or let
  go of a ladder in time, or the camera does not switch to IVA (#1468)

## service/KerbalEngineerRedux

- **Breaking:** Fail with a timeout error when Kerbal Engineer Redux does not simulate the
  vessel in time (#1468)

## service/ScanSat

- Free the map of `Map` when its client disconnects during the call (#1468)

## service/RasterPropMonitor

- Release the button of `PressButton` and `PressPageButton` when the client disconnects during
  the call (#1468)

## experimental/ksa

- Mod
  - **Breaking:** Refuse an event or function stream that calls a procedure that takes several
    ticks, such as setting `KSA.Engine.Active` or `KFS.Computer.ReadGlobal`, when it is built
    (#1468)
- Game
  - **Breaking:** Fail with a timeout error when a kitten does not go on EVA or board in
    time (#1468)
  - **Breaking:** Fail with a timeout error when a launched or duplicated vehicle is not created
    in time, or a teleport does not place the vehicle on its orbit (#1468)
