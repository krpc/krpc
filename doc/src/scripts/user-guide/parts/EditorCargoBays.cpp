#include <iostream>
#include <krpc.hpp>
#include <krpc/services/space_center.hpp>

int main() {
  auto conn = krpc::connect();
  krpc::services::SpaceCenter space_center(conn);
  // [docs]
  auto parts = space_center.editor().vessel().parts();
  for (auto bay : parts.cargo_bays()) {
    bay.set_open(true);
    std::cout << bay.part().title() << std::endl;
  }
  // [/docs]
}
