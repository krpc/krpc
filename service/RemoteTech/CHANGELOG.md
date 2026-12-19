## [v0.9.0]

- Derive `Antenna` from `SpaceCenter.Module`, and return an antenna module from
  `SpaceCenter.Part.modules` as an `Antenna` (#1461)
- **Breaking:** Limit `Antenna.HasConnection` and `Antenna.TargetVessel` to flight (#1501)
- **Breaking:** Limit `Comms` to flight, the space center and the tracking station (#1501)

## [v0.7.0]

- An `Antenna` whose part is destroyed, or that is no longer an antenna, and a `Comms` whose
  vessel is gone, raise `KRPC.ObjectDestroyedException` (#1051)

## [v0.6.0]
- Fix `RemoteTech.Available` incorrectly reporting false in game scenes other than flight (#937)

## [v0.3.7]
- Add `RemoteTech.Available`
- Change required RemoteTech version to 1.8.0

## [v0.3.3]
- Moved from `SpaceCenter` to separate service
- Support RemoteTech 1.7
- Add individual `Antenna` objects
- Add support for getting and setting an antennas target
