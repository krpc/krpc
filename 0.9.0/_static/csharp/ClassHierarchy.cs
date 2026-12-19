using System;
using System.Collections.Generic;
using KRPC.Client;
using KRPC.Client.Services.SpaceCenter;

class Program {
    public static void Main() {
        using (var connection = new Connection()) {
            var vessel = connection.SpaceCenter().ActiveVessel;
            // [docs]
            var parts = vessel.Parts;
            var deployables = new List<DeployablePart>();
            deployables.AddRange(parts.SolarPanels);
            deployables.AddRange(parts.Antennas);

            foreach (var deployable in deployables) {
                // Declared by DeployablePart
                Console.WriteLine(deployable.Deployed);
                if (deployable is SolarPanel panel)
                    Console.WriteLine(panel.EnergyFlow);
            }
            // [/docs]
        }
    }
}
