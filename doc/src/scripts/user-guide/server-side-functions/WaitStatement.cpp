#include <iostream>
#include <krpc.hpp>
#include <krpc/function_stream.hpp>
#include <krpc/services/krpc.hpp>
#include <krpc/services/space_center.hpp>
#include <vector>

int main() {
  auto conn = krpc::connect();
  krpc::services::SpaceCenter sc(conn);
  auto vessel = sc.active_vessel().value();
  auto flight = vessel.flight();
  typedef krpc::services::KRPC::Expression Expr;
  auto mean_altitude = flight.mean_altitude_call();
  // [docs]
  auto e = Expr::bind(conn);
  // Wait until the vessel climbs past 1000 m, then read its altitude
  auto altitude = e.call(mean_altitude);
  auto expr = e.block(std::vector<Expr>(
      {e.wait_until(e.greater_than(altitude, e.constant_double(1000)),
                    e.constant_int(0)),
       altitude}));
  std::cout << krpc::run<double>(expr) << std::endl;
  // [/docs]
}
