## service/SpaceCenter

- Fix `Engine.Mode` and `Engine.AutoModeSwitch` returning the old value straight after they
  are set (#1497)
- Fix `Engine.MaxThrustAt` throwing for an air-breathing engine in the editor (#1497)
- Fix `Part.Config` and `Module.Config` failing when there is no configuration, as they
  return `null` (#1497)
