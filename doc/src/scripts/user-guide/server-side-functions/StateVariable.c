#include <krpc_cnano.h>
#include <krpc_cnano/functions.h>
#include <krpc_cnano/services/krpc.h>
#include <krpc_cnano/services/space_center.h>
#include <stdio.h>

int main() {
  krpc_connection_t conn;
  if (krpc_open_serial(&conn, "COM0") != KRPC_OK) return 1;
  if (krpc_connect(conn, "State variable example") != KRPC_OK) return 1;

  krpc_SpaceCenter_Vessel_t vessel;
  krpc_SpaceCenter_ActiveVessel(conn, &vessel);

  // [docs]
  // updates = 0, kept from one evaluation to the next
  krpc_KRPC_Expression_t zero, updates;
  krpc_KRPC_Expression_ConstantInt(conn, &zero, 0);
  krpc_KRPC_Expression_StateVariable(conn, &updates, KRPC_STR("updates"),
                                     zero);

  // if (vessel.thrust > 0) updates++;
  krpc_schema_ProcedureCall thrust_call;
  krpc_SpaceCenter_Vessel_Thrust_call(&thrust_call, vessel);
  krpc_KRPC_Expression_t thrust, no_thrust, firing;
  krpc_KRPC_Expression_Call(conn, &thrust, &thrust_call);
  krpc_free_procedure_call(&thrust_call);
  krpc_KRPC_Expression_ConstantFloat(conn, &no_thrust, 0);
  krpc_KRPC_Expression_GreaterThan(conn, &firing, thrust, no_thrust);
  krpc_KRPC_Expression_t one, sum, increment, check;
  krpc_KRPC_Expression_ConstantInt(conn, &one, 1);
  krpc_KRPC_Expression_Add(conn, &sum, updates, one);
  krpc_KRPC_Expression_Assign(conn, &increment, updates, sum);
  krpc_KRPC_Expression_IfThen(conn, &check, firing, increment);

  // return updates;
  krpc_KRPC_Expression_t statement_items[2] = {check, updates};
  krpc_list_object_t statements = {2, statement_items};
  krpc_KRPC_Expression_t counter;
  krpc_KRPC_Expression_Block(conn, &counter, &statements);

  // Run the function in a loop, as this client has no streams
  while (true) {
    krpc_bytes_t data = KRPC_BYTES_NULL;
    if (krpc_run_function(conn, &data, NULL, counter, NULL) != KRPC_OK)
      break;
    int32_t runs;
    pb_istream_t stream = pb_istream_from_buffer(data.data, data.size);
    krpc_decode_int32(&stream, &runs);
    krpc_free_bytes(&data);
    printf("Runs with the engines firing: %d\n", (int)runs);
  }
  // [/docs]

  krpc_disconnect(conn);
}
