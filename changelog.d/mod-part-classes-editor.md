## service/SpaceCenter

- Fix `Engine.ThrustReversed` and `ToggleThrustReversal` also reversing the symmetry
  counterparts of a KerbalActuators propeller (#1501)

## service/InfernalRobotics

- Add `Servo`, which gives the servo on a part, for servos in the editor (#1501)

## service/DockingCamera

- **Breaking:** Limit `Camera.Image` to flight (#1501)

## service/LiDAR

- **Breaking:** Limit `Laser.Cloud` to flight (#1501)

## service/RemoteTech

- **Breaking:** Limit `Antenna.HasConnection` and `Antenna.TargetVessel` to flight (#1501)
- **Breaking:** Limit `Comms` to flight, the space center and the tracking station (#1501)
