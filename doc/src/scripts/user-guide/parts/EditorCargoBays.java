import krpc.client.Connection;
import krpc.client.services.SpaceCenter;
import krpc.client.services.SpaceCenter.CargoBay;
import krpc.client.services.SpaceCenter.Parts;

public class EditorCargoBays {
  public static void main(String[] args) {
    try (Connection connection = Connection.newInstance()) {
      SpaceCenter spaceCenter = SpaceCenter.newInstance(connection);
      // [docs]
      Parts parts = spaceCenter.getEditor().getVessel().getParts();
      for (CargoBay bay : parts.getCargoBays()) {
        bay.setOpen(true);
        System.out.println(bay.getPart().getTitle());
      }
      // [/docs]
    }
  }
}
