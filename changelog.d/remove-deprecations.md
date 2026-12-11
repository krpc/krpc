## service/SpaceCenter

- **Breaking:** Remove `Orbit.OrbitalSpeed`, `Orbit.OrbitalSpeedAt` and `Orbit.OrbitalEnergy`.
  Use `Orbit.Speed`, `Orbit.SpeedAt` and `Orbit.SpecificEnergy` (#1502)
- **Breaking:** Remove `Part.AddForce` and `Part.InstantaneousForce`. Use `Debug.AddForce` and
  `Debug.InstantaneousForce` (#1502)

## client/python

- **Breaking:** Remove `Connection.stream`. Use `add_stream` in a `with` statement (#1502)

## client/lua

- **Breaking:** Remove `krpc.platform.sleep`. Use luasocket's `socket.sleep` (#1502)

## client/java

- **Breaking:** Stop accepting the connection as the first argument to `addStream` and `getCall`
  for a static method (#1502)

## tools/krpctools

- **Breaking:** Remove the `--ksp` option of `krpc-clientgen`. Use `--reference-dir` (#1502)

## service/LiDAR

- **Breaking:** Remove the `LIDAR` service. Use `SpaceCenter.RaycastDistance`, and delete
  `GameData/kRPC/KRPC.LiDAR.dll` from an install upgraded by hand (#1502)
