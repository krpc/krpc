## [v0.9.0]

- Fix `SetCircularOrbit` and `SetOrbit` never returning when called just after a launch (#1427)
- Add `SpawnAsteroid` and `SpawnComet`, which spawn an untracked asteroid or comet on a given
  orbit (#1455)

## [v0.7.0]

- Initial version. Provides RPCs to modify the state of the simulation directly: teleporting a
  vessel, setting its position, velocity and attitude, applying forces to its parts, filling
  its resource tanks, and the game's debug menu cheats (#1033)
