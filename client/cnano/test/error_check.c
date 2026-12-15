/* Builds only when the header includes what its KRPC_CHECK calls, so it includes nothing else */
#include <krpc_cnano/error.h>

int main(void) {
  KRPC_CHECK(KRPC_OK);
  return 0;
}
