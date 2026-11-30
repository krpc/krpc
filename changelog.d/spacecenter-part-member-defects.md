## service/SpaceCenter

- Parts
  - Fix `Thruster.InitialThrustPosition` and `InitialThrustDirection` throwing on a thruster
    with no gimbal (#1436)
  - Make `Experiment.Title` throw a clear error for an experiment with no definition, such as a
    Breaking Ground scanning arm (#1436)
  - Fix the velocity of a part's reference frames throwing in the editor (#1436)
  - Update the right-click menu slider when setting `ControlSurface.AuthorityLimiter` (#1436)
  - Run the docking port's own handler when setting `DockingPort.RotationLocked` (#1436)
  - Fix `Fairing.Jettisoned` reading true for a ProceduralFairings fairing with its decoupler
    option off (#1436)
  - Throw when setting a `PartField` in flight that the part menu changes only in the editor,
    such as a B9PartSwitch subtype (#1436)
