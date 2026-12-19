import krpc.client.Connection;
import krpc.client.Stream;
import krpc.client.services.KRPC.Expression;
import krpc.client.services.SpaceCenter;
import krpc.client.services.SpaceCenter.Vessel;

import java.util.Arrays;

public class StateVariable {
  public static void main(String[] args) throws InterruptedException {
    try (Connection connection = Connection.newInstance()) {
      Vessel vessel =
          SpaceCenter.newInstance(connection).getActiveVessel();
      Expression.Bound e = Expression.bind(connection);

      // [docs]
      // updates = 0, kept from one evaluation to the next
      Expression updates =
          e.stateVariable("updates", e.constantInt(0));
      // if (vessel.getThrust() > 0) updates++;
      // return updates;
      Expression thrust =
          e.call(connection.getCall(vessel, "getThrust"));
      Expression counter = e.block(Arrays.asList(
          e.ifThen(
              e.greaterThan(thrust, e.constantFloat(0)),
              e.assign(updates, e.add(updates, e.constantInt(1)))),
          updates));

      Stream<Integer> stream = connection.addStream(counter);
      // [/docs]
      while (true) {
        System.out.println(
            "Updates with the engines firing: " + stream.get());
        Thread.sleep(1000);
      }
    }
  }
}
