using System;
using KRPC.Client;
using KRPC.Client.Services.SpaceCenter;

class Program {
    public static void Main () {
        var connection = new Connection ();
        var spaceCenter = connection.SpaceCenter ();
        var vessel = spaceCenter.ActiveVessel;
        var flight = vessel.Flight ();
        // [docs]
        // Wait on the server for the vessel to climb past 1000 m,
        // failing after 3000 ticks, one minute of game time
        connection.Run (() => Function.WaitUntil (
            () => flight.MeanAltitude > 1000, 3000));
        Console.WriteLine ("Altitude reached 1000m");
        // [/docs]
    }
}
