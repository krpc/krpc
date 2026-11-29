## service/SpaceCenter

- Parts
  - Fix `Thruster.InitialThrustPosition` and `InitialThrustDirection` throwing on a thruster
    with no gimbal (#1436)
  - Make `Experiment.Title` throw a clear error for an experiment with no definition, such as a
    Breaking Ground scanning arm (#1436)
