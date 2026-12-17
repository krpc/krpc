#include <krpc_cnano.h>
#include <krpc_cnano/services/space_center.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "Memory example") != KRPC_OK) return 1;

  // [docs]
  krpc_list_string_t names = KRPC_NULL_LIST;
  krpc_SpaceCenter_LaunchableVessels(conn, &names, KRPC_STR("VAB"));
  for (size_t i = 0; i < names.size; i++)
    printf("VAB: %s\n", names.items[i].data);

  // The second call reuses the list, and replaces the strings in it
  krpc_SpaceCenter_LaunchableVessels(conn, &names, KRPC_STR("SPH"));
  for (size_t i = 0; i < names.size; i++)
    printf("SPH: %s\n", names.items[i].data);

  // Free the list and the strings it holds
  krpc_free_list_string(&names);
  // [/docs]

  krpc_disconnect(conn);
}
