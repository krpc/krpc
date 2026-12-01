## service/SpaceCenter

- Add the base classes `RoboticServo` and `RoboticPositionServo` for the robotic hinges, pistons,
  rotation servos and rotors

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
