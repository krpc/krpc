#ifdef _WIN32
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#define sleep(seconds) Sleep((seconds) * 1000)
#else
#include <unistd.h>
#endif
#include <krpc_cnano.h>
#include <krpc_cnano/services/infernal_robotics.h>
#include <krpc_cnano/services/space_center.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "InfernalRobotics Example") != KRPC_OK) return 1;
  krpc_SpaceCenter_Vessel_t vessel;
  krpc_SpaceCenter_ActiveVessel(conn, &vessel);

  krpc_InfernalRobotics_ServoGroup_t group;
  krpc_InfernalRobotics_ServoGroupWithName(conn, &group, vessel,
                                           KRPC_STR("MyGroup"));
  if (!group) printf("Group not found\n");

  krpc_list_object_t servos = KRPC_NULL_LIST;
  krpc_InfernalRobotics_ServoGroup_Servos(conn, &servos, group);
  for (size_t i = 0; i < servos.size; i++) {
    krpc_InfernalRobotics_Servo_t servo = servos.items[i];
    krpc_string_t name = KRPC_STRING_NULL;
    krpc_InfernalRobotics_Servo_Name(conn, &name, servo);
    float position;
    krpc_InfernalRobotics_Servo_Position(conn, &position, servo);
    printf("%s %.2f\n", name.data, position);
  }

  krpc_InfernalRobotics_ServoGroup_MoveRight(conn, group);
  sleep(1);
  krpc_InfernalRobotics_ServoGroup_Stop(conn, group);
}
