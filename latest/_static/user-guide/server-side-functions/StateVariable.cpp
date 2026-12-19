#include <chrono>
#include <iostream>
#include <krpc.hpp>
#include <krpc/function_stream.hpp>
#include <krpc/services/krpc.hpp>
#include <krpc/services/space_center.hpp>
#include <thread>
#include <vector>

int main() {
  auto conn = krpc::connect();
  krpc::services::SpaceCenter sc(conn);
  auto vessel = sc.active_vessel().value();
  typedef krpc::services::KRPC::Expression Expr;
  auto e = Expr::bind(conn);

  // [docs]
  // updates = 0, kept from one evaluation to the next
  auto updates = e.state_variable("updates", e.constant_int(0));
  // if (vessel.thrust() > 0) updates++;
  // return updates;
  auto thrust = e.call(vessel.thrust_call());
  auto counter = e.block(std::vector<Expr>(
      {e.if_then(e.greater_than(thrust, e.constant_float(0)),
                 e.assign(updates, e.add(updates, e.constant_int(1)))),
       updates}));

  auto stream = krpc::add_stream<int32_t>(counter);
  // [/docs]
  while (true) {
    std::cout << "Updates with the engines firing: " << stream()
              << std::endl;
    std::this_thread::sleep_for(std::chrono::seconds(1));
  }
}
