using System;
using KRPC.Client;
using KRPC.Client.Services.SpaceCenter;

class EditorCargoBays {
    public static void Main () {
        using (var connection = new Connection ()) {
            var spaceCenter = connection.SpaceCenter ();
            // [docs]
            var parts = spaceCenter.Editor.Vessel.Parts;
            foreach (var bay in parts.CargoBays) {
                bay.Open = true;
                Console.WriteLine (bay.Part.Title);
            }
            // [/docs]
        }
    }
}
