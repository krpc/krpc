using System;
using KRPC.Client;
using KRPC.Client.Services.SpaceCenter;

class SpaceObjectsExample
{
    public static void Main ()
    {
        using (var connection = new Connection ("Space Objects Example")) {
            foreach (var vessel in connection.SpaceCenter ().SpaceObjects) {
                var spaceObject = vessel.SpaceObject;
                if (!spaceObject.Tracked) {
                    spaceObject.StartTracking ();
                    Console.WriteLine ("Tracking " + vessel.Name);
                }
            }
        }
    }
}
