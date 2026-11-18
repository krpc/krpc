## service/Debug

- Fix `SetCircularOrbit` and `SetOrbit` never returning when called just after a launch (#1427)

## tools/krpctools

- Testing against a live game
  - Add `-n` to the pytest plugin, which runs the tests on several games at once on Linux
    (#1427)
  - Install low graphics settings and a small window with the game, unless
    `--keep-game-settings` is given (#1427)
