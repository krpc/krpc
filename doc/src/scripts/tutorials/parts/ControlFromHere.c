#include <krpc_cnano.h>
#include <krpc_cnano/services/space_center.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "Control from here") != KRPC_OK) return 1;

  krpc_SpaceCenter_Vessel_t vessel;
  krpc_SpaceCenter_ActiveVessel(conn, &vessel);

  krpc_SpaceCenter_Parts_t parts;
  krpc_SpaceCenter_Vessel_Parts(conn, &parts, vessel);

  krpc_list_object_t docking_port_parts = KRPC_NULL_LIST;
  krpc_SpaceCenter_Parts_WithTitle(conn, &docking_port_parts, parts,
                                   KRPC_STR("Clamp-O-Tron Docking Port"));
  if (docking_port_parts.size == 0) {
    krpc_free_list_object(&docking_port_parts);
    krpc_disconnect(conn);
    return 1;
  }
  krpc_object_t part = docking_port_parts.items[0];
  krpc_free_list_object(&docking_port_parts);
  krpc_SpaceCenter_Parts_set_Controlling(conn, parts, part);

  krpc_disconnect(conn);
}
