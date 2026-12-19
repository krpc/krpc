import krpc.client.Connection;
import krpc.client.services.SpaceCenter;
import krpc.client.services.SpaceCenter.SpaceObject;
import krpc.client.services.SpaceCenter.Vessel;

public class SpaceObjectsExample {
    public static void main(String[] args) {
        try (Connection connection =
                 Connection.newInstance("Space Objects Example")) {
            SpaceCenter spaceCenter = SpaceCenter.newInstance(connection);
            for (Vessel vessel : spaceCenter.getSpaceObjects()) {
                SpaceObject spaceObject = vessel.getSpaceObject();
                if (!spaceObject.getTracked()) {
                    spaceObject.startTracking();
                    System.out.println("Tracking " + vessel.getName());
                }
            }
        }
    }
}
