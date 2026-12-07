## service/SpaceCenter

- Vessels and crew
  - Add `SpaceCenter.SpaceObjects`, the asteroids and comets in the game, and
    `Vessel.SpaceObject`, with their kind, size class and comet type (#1455)
  - Start and stop tracking an asteroid or comet, and read its signal strength and time to
    signal loss (#1455)

## service/Debug

- Add `SpawnAsteroid` and `SpawnComet`, which spawn an untracked asteroid or comet on a given
  orbit (#1455)
