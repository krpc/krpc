## service/SpaceCenter

- **Breaking:** Remove `Orbit.OrbitalSpeed`, `Orbit.OrbitalSpeedAt` and `Orbit.OrbitalEnergy`.
  Use `Orbit.Speed`, `Orbit.SpeedAt` and `Orbit.SpecificEnergy`
- **Breaking:** Remove `Part.AddForce` and `Part.InstantaneousForce`. Use `Debug.AddForce` and
  `Debug.InstantaneousForce`

## client/python

- **Breaking:** Remove `Connection.stream`. Use `add_stream` in a `with` statement

## client/lua

- **Breaking:** Remove `krpc.platform.sleep`. Use luasocket's `socket.sleep`

## client/java

- **Breaking:** Stop accepting the connection as the first argument to `addStream` and `getCall`
  for a static method

## tools/krpctools

- **Breaking:** Remove the `--ksp` option of `krpc-clientgen`. Use `--reference-dir`

## service/LiDAR

- **Breaking:** Remove the `LIDAR` service. Use `SpaceCenter.RaycastDistance`, and delete
  `GameData/kRPC/KRPC.LiDAR.dll` from an install upgraded by hand
