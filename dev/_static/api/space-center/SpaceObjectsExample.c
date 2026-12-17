#include <krpc_cnano.h>
#include <krpc_cnano/services/space_center.h>
#include <stdio.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "Space Objects Example") != KRPC_OK) return 1;

  krpc_list_object_t vessels = KRPC_NULL_LIST;
  krpc_SpaceCenter_SpaceObjects(conn, &vessels);
  for (size_t i = 0; i < vessels.size; i++) {
    krpc_SpaceCenter_SpaceObject_t space_object;
    krpc_SpaceCenter_Vessel_SpaceObject(conn, &space_object,
                                        vessels.items[i]);
    bool tracked;
    krpc_SpaceCenter_SpaceObject_Tracked(conn, &tracked, space_object);
    if (!tracked) {
      krpc_SpaceCenter_SpaceObject_StartTracking(conn, space_object);
      krpc_string_t name = KRPC_STRING_NULL;
      krpc_SpaceCenter_Vessel_Name(conn, &name, vessels.items[i]);
      printf("Tracking %s\n", name.data);
      krpc_free_string(&name);
    }
  }
  krpc_free_list_object(&vessels);
  krpc_disconnect(conn);
}
