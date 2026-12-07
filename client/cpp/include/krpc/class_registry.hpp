#pragma once

#include <cstdint>
#include <map>
#include <mutex>
#include <optional>
#include <shared_mutex>
#include <string>
#include <utility>

namespace krpc {
namespace detail {

// A class a generated header defines, by its service id and class id. The names are copies,
// so an entry outlives a shared library that registered it and is then unloaded
struct ClassInfo {
  std::string service;
  std::string name;
  uint32_t base_service_id;
  uint32_t base_class_id;
};

// The registered classes. A shared library loaded later registers its classes while
// stream threads decode, so the mutex guards the map
struct ClassRegistry {
  std::shared_mutex mutex;
  std::map<std::pair<uint32_t, uint32_t>, ClassInfo> classes;
};

inline ClassRegistry& registry() {
  static ClassRegistry result;
  return result;
}

// Called as each generated header is initialized, as the program starts. A class that
// fails to register, as memory runs out, leaves its objects of their declared class
inline bool register_class(uint32_t service_id, uint32_t class_id, const ClassInfo& info) noexcept {
  try {
    auto& registry = detail::registry();
    std::unique_lock<std::shared_mutex> lock(registry.mutex);
    registry.classes.emplace(std::make_pair(service_id, class_id), info);
    return true;
  } catch (...) {
    return false;
  }
}

// The class with the given ids, or null if no generated header the program includes has it.
// An entry is never changed or removed once added, so the pointer stays valid after the lock
inline const ClassInfo* find_class(uint32_t service_id, uint32_t class_id) {
  auto& registry = detail::registry();
  std::shared_lock<std::shared_mutex> lock(registry.mutex);
  auto it = registry.classes.find({service_id, class_id});
  return it == registry.classes.end() ? nullptr : &it->second;
}

// Whether the class with the given ids is the base class with the other ids, or derives from
// it. Empty if the program does not have the class
inline std::optional<bool> derives(uint32_t service_id, uint32_t class_id, uint32_t base_service_id,
                                   uint32_t base_class_id) {
  auto& registry = detail::registry();
  std::shared_lock<std::shared_mutex> lock(registry.mutex);
  bool known = false;
  while (service_id != 0) {
    if (service_id == base_service_id && class_id == base_class_id) return true;
    auto it = registry.classes.find({service_id, class_id});
    if (it == registry.classes.end()) break;
    known = true;
    service_id = it->second.base_service_id;
    class_id = it->second.base_class_id;
  }
  if (!known) return std::nullopt;
  return false;
}

}  // namespace detail
}  // namespace krpc
