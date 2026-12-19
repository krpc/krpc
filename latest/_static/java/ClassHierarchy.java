import java.util.ArrayList;
import java.util.List;
import krpc.client.Connection;
import krpc.client.services.SpaceCenter;
import krpc.client.services.SpaceCenter.DeployablePart;
import krpc.client.services.SpaceCenter.Parts;
import krpc.client.services.SpaceCenter.SolarPanel;
import krpc.client.services.SpaceCenter.Vessel;

public class ClassHierarchy {
  public static void main(String[] args) {
    try (Connection connection = Connection.newInstance()) {
      Vessel vessel = SpaceCenter.newInstance(connection).getActiveVessel();
      // [docs]
      Parts parts = vessel.getParts();
      List<DeployablePart> deployables = new ArrayList<>();
      deployables.addAll(parts.getSolarPanels());
      deployables.addAll(parts.getAntennas());

      for (DeployablePart deployable : deployables) {
        // Declared by DeployablePart
        System.out.println(deployable.getDeployed());
        if (deployable instanceof SolarPanel) {
          SolarPanel panel = (SolarPanel) deployable;
          System.out.println(panel.getEnergyFlow());
        }
      }
      // [/docs]
    }
  }
}
