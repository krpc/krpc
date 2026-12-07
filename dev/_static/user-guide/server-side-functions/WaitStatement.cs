using System;
using System.Collections.Generic;
using KRPC.Client;
using KRPC.Client.Services.KRPC;
using KRPC.Client.Services.SpaceCenter;

class Program {
    public static void Main () {
        var connection = new Connection ();
        var spaceCenter = connection.SpaceCenter ();
        var vessel = spaceCenter.ActiveVessel;
        var flight = vessel.Flight ();
        var meanAltitude = Connection.GetCall (() => flight.MeanAltitude);
        // [docs]
        var e = Expression.Bind (connection);
        // Wait until the vessel climbs past 1000 m, then read its altitude
        var altitude = e.Call (meanAltitude);
        var expr = e.Block (new List<Expression> {
            e.WaitUntil (
                e.GreaterThan (altitude, e.ConstantDouble (1000)),
                e.ConstantInt (0)),
            altitude
        });
        Console.WriteLine (connection.Run<double> (expr));
        // [/docs]
    }
}
