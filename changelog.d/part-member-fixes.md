## service/SpaceCenter

- Fix `Engine.MaxThrustAt` throwing for an air-breathing engine in the editor
- Fix `Part.Config` and `Module.Config` failing when there is no configuration, as they
  return `null`
