## [v0.9.0]

- Derive `Scanner` from `SpaceCenter.Module`, and return a scanner module from
  `SpaceCenter.Part.modules` as a `Scanner` (#1461)
- Make `Scanner` and `ScanSat.Scanner` available in the editor, except `Scanner.Active` and
  `Scanner.State` (#1461)
- Free the map of `Map` when its client disconnects during the call (#1468)

## [v0.8.0]

- Add the SCANsat service, with scan coverage, the terrain, biome, anomaly and resource data the
  scans reveal, control of the scanners, and maps of a body as PNG or JPEG images (#1328)
