#include <iostream>
#include <krpc.hpp>
#include <krpc/services/space_center.hpp>
#include <vector>

using krpc::services::SpaceCenter;

int main() {
  auto conn = krpc::connect();
  auto vessel = SpaceCenter(conn).active_vessel().value();
  // [docs]
  auto parts = vessel.parts();
  std::vector<SpaceCenter::DeployablePart> deployables;
  for (const auto& panel : parts.solar_panels())
    deployables.push_back(panel);
  for (const auto& antenna : parts.antennas())
    deployables.push_back(antenna);

  for (auto deployable : deployables) {
    // Declared by DeployablePart
    std::cout << deployable.deployed() << std::endl;
    if (krpc::is_a<SpaceCenter::SolarPanel>(deployable)) {
      auto panel = krpc::cast<SpaceCenter::SolarPanel>(deployable);
      std::cout << panel.energy_flow() << std::endl;
    }
  }
  // [/docs]
}
