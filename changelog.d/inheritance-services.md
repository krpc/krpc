## service/SpaceCenter

- Add the base classes `RoboticServo` and `RoboticPositionServo` for the robotic hinges, pistons,
  rotation servos and rotors
- Add the base class `DeployablePart` for antennas, landing legs, radiators, solar panels and
  wheels
- **Breaking:** Report `Radiator.Deployed`, `SolarPanel.Deployed`, `Control.Radiators` and
  `Control.SolarPanels` as false until the parts are fully deployed
- Add the base class `Undercarriage` for landing legs and wheels
- Add `Leg.Grounded` and `Leg.HasSuspension`
- **Deprecated:** `Leg.IsGrounded`, superseded by `Leg.Grounded`

## service/Drawing

- Add the base classes `Drawable`, `Path`, `FramedPath`, `SphereShape` and `Marker`
- **Breaking:** Add a class named `Path`, which C# code importing both `System.IO` and the service
  must qualify
- Throw an exception when setting the color of a removed map marker, as for the other drawing
  objects

## service/UI

- Add the base classes `Object`, `Control` and `Container`
- **Breaking:** Add classes named `Object` and `Container`, which C# or Java code importing the
  whole service must qualify where another `Object` or `Container` is in scope
- Add the base class `InputControl` for dropdowns, input fields, sliders and toggles

## service/DockingCamera

- Derive `Camera` from `SpaceCenter.Module`, and return a camera module from
  `SpaceCenter.Part.modules` as a `Camera`

## service/RemoteTech

- Derive `Antenna` from `SpaceCenter.Module`, and return an antenna module from
  `SpaceCenter.Part.modules` as an `Antenna`

## service/ScanSat

- Derive `Scanner` from `SpaceCenter.Module`, and return a scanner module from
  `SpaceCenter.Part.modules` as a `Scanner`
- Make `Scanner` and `ScanSat.Scanner` available in the editor, except `Scanner.Active` and
  `Scanner.State`

## service/MechJeb

- Add the base class `ComputerModule` for the modules a client can enable and disable, and the
  base classes `Operation` and `TimedOperation` for the maneuver planner's operations
