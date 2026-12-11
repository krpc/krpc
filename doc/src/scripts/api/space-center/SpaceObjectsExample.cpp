#include <iostream>
#include <krpc.hpp>
#include <krpc/services/space_center.hpp>

int main() {
  auto conn = krpc::connect("Space Objects Example");
  krpc::services::SpaceCenter space_center(conn);
  for (auto vessel : space_center.space_objects()) {
    auto space_object = vessel.space_object().value();
    if (!space_object.tracked()) {
      space_object.start_tracking();
      std::cout << "Tracking " << vessel.name() << std::endl;
    }
  }
}
