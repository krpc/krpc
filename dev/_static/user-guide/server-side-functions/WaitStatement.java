import krpc.client.Connection;
import krpc.client.services.KRPC.Expression;
import krpc.client.services.SpaceCenter;
import krpc.client.services.SpaceCenter.Flight;
import krpc.client.services.SpaceCenter.Vessel;
import krpc.schema.KRPC.ProcedureCall;

import java.util.Arrays;

public class WaitStatement {
  public static void main(String[] args) {
    try (Connection connection = Connection.newInstance()) {
      SpaceCenter spaceCenter = SpaceCenter.newInstance(connection);
      Vessel vessel = spaceCenter.getActiveVessel();
      Flight flight = vessel.flight(null);
      ProcedureCall meanAltitude =
          connection.getCall(flight, "getMeanAltitude");
      // [docs]
      Expression.Bound e = Expression.bind(connection);
      // Wait until the vessel climbs past 1000 m, then read its altitude
      Expression altitude = e.call(meanAltitude);
      Expression expr = e.block(Arrays.asList(
          e.waitUntil(
              e.greaterThan(altitude, e.constantDouble(1000)),
              e.constantInt(0)),
          altitude));
      double result = connection.run(expr);
      System.out.println(result);
      // [/docs]
    }
  }
}
