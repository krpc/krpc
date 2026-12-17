#include <krpc_cnano.h>
#include <krpc_cnano/services/ksa.h>
#include <stdio.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_tcp(&conn, "127.0.0.1", 50000) != KRPC_OK) return 1;
  if (krpc_connect(conn, "Launch") != KRPC_OK) return 1;

  krpc_KSA_Vehicle_t vehicle;
  krpc_KSA_LaunchVehicle(conn, &vehicle, KRPC_STR("Rocket"),
                         KRPC_STR("CCSFS LC-39A"));
  krpc_KSA_AutoPilot_t auto_pilot;
  krpc_KSA_Vehicle_AutoPilot(conn, &auto_pilot, vehicle);
  krpc_KSA_Control_t control;
  krpc_KSA_Vehicle_Control(conn, &control, vehicle);
  krpc_KSA_Flight_t flight;
  krpc_KSA_Vehicle_Flight(conn, &flight, vehicle);
  krpc_string_t name = KRPC_STRING_NULL;
  krpc_KSA_Vehicle_Name(conn, &name, vehicle);

  krpc_KSA_AutoPilot_TargetPitchAndHeading(conn, auto_pilot, 90, 90);
  krpc_KSA_AutoPilot_Engage(conn, auto_pilot);
  krpc_KSA_Control_set_Throttle(conn, control, 1);
  krpc_KSA_Control_ActivateNextSequence(conn, NULL, control);
  krpc_KSA_Control_set_EngineOn(conn, control, true);
  printf("%s has launched\n", name.data);

  double mean_altitude = 0;
  while (mean_altitude < 10000)
    krpc_KSA_Flight_MeanAltitude(conn, &mean_altitude, flight);

  krpc_KSA_Control_set_EngineOn(conn, control, false);
  krpc_KSA_AutoPilot_Disengage(conn, auto_pilot);
  printf("%s reached 10 km\n", name.data);
  krpc_free_string(&name);
}
