#include <krpc_cnano.h>
#include <krpc_cnano/services/space_center.h>
#include <stdio.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "EditorCargoBays") != KRPC_OK) return 1;

  // [docs]
  krpc_SpaceCenter_Editor_t editor;
  krpc_SpaceCenter_Editor(conn, &editor);
  krpc_SpaceCenter_EditorVessel_t vessel;
  krpc_SpaceCenter_Editor_Vessel(conn, &vessel, editor);
  krpc_SpaceCenter_Parts_t parts;
  krpc_SpaceCenter_EditorVessel_Parts(conn, &parts, vessel);
  krpc_list_object_t bays = KRPC_NULL_LIST;
  krpc_SpaceCenter_Parts_CargoBays(conn, &bays, parts);
  for (size_t i = 0; i < bays.size; i++) {
    krpc_SpaceCenter_CargoBay_t bay = bays.items[i];
    krpc_SpaceCenter_CargoBay_set_Open(conn, bay, true);
    krpc_SpaceCenter_Part_t part;
    krpc_SpaceCenter_CargoBay_Part(conn, &part, bay);
    krpc_string_t title = KRPC_STRING_NULL;
    krpc_SpaceCenter_Part_Title(conn, &title, part);
    printf("%s\n", title.data);
    krpc_free_string(&title);
  }
  krpc_free_list_object(&bays);
  // [/docs]

  krpc_disconnect(conn);
}
