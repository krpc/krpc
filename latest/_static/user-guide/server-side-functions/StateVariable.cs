using System;
using System.Collections.Generic;
using System.Threading;
using KRPC.Client;
using KRPC.Client.Services.KRPC;
using KRPC.Client.Services.SpaceCenter;

class Program {
    public static void Main() {
        var connection = new Connection();
        var vessel = connection.SpaceCenter().ActiveVessel;
        var e = Expression.Bind(connection);

        // [docs]
        // updates = 0, kept from one evaluation to the next
        var updates = e.StateVariable("updates", e.ConstantInt(0));
        // if (vessel.Thrust > 0) updates++;
        // return updates;
        var thrust = e.Call(Connection.GetCall(() => vessel.Thrust));
        var counter = e.Block(new List<Expression> {
            e.IfThen(
                e.GreaterThan(thrust, e.ConstantFloat(0)),
                e.Assign(updates, e.Add(updates, e.ConstantInt(1)))),
            updates
        });

        var stream = connection.AddStream<int>(counter);
        // [/docs]
        while (true) {
            Console.WriteLine(
                "Updates with the engines firing: " + stream.Get());
            Thread.Sleep(1000);
        }
    }
}
