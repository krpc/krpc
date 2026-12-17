#include <krpc_cnano.h>
#include <krpc_cnano/services/space_center.h>
#include <string.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "Strings example") != KRPC_OK) return 1;
  krpc_SpaceCenter_Vessel_t vessel;
  krpc_SpaceCenter_ActiveVessel(conn, &vessel);

  // [docs]
  // Receive the vessel's name into a buffer on the stack
  KRPC_STRING(name, 32);
  krpc_error_t error = krpc_SpaceCenter_Vessel_Name(conn, &name, vessel);
  if (error == KRPC_OK)
    printf("%s, %zu characters\n", name.data, name.size);
  else if (error == KRPC_ERROR_BUFFER_TOO_SMALL)
    printf("The name needs %zu characters\n",
           krpc_get_error_info()->needed_size);

  // Rename the vessel to the first word of its name, without copying it
  krpc_string_t word = {strcspn(name.data, " "), name.data, 0};
  krpc_SpaceCenter_Vessel_set_Name(conn, vessel, word);

  // Pass a literal
  krpc_SpaceCenter_Vessel_set_Name(conn, vessel, KRPC_STR("My Vessel"));
  // [/docs]

  krpc_disconnect(conn);
}
