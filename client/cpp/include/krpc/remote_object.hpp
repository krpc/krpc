#pragma once

#include <cstdint>
#include <ostream>
#include <stdexcept>
#include <string>
#include <type_traits>
#include <typeinfo>
#include <utility>

#include "krpc/class_registry.hpp"
#include "krpc/connection.hpp"

namespace krpc {

template <typename T>
class RemoteObject {
 public:
  RemoteObject();
  RemoteObject(const Connection& connection, uint64_t id);
  template <typename U>
  friend std::ostream& operator<<(std::ostream&, const RemoteObject<U>&);
  template <typename U>
  friend bool operator==(const RemoteObject<U>&, const RemoteObject<U>&);
  template <typename U>
  friend bool operator<(const RemoteObject<U>&, const RemoteObject<U>&);
  // Public because the encoder and decoder need them. Granting access with 'friend' would
  // introduce a circular dependency between this header and theirs. Mutable as a connection is
  // a handle, which a const object calls through.
  mutable Connection _connection;
  uint64_t _id;
  // Whether the object was default-constructed, and so identifies nothing
  bool _default;
  // The service id and class id of the object's own class. A generated class sets those of its
  // class, and the decoder those the server names the object with
  uint32_t _service_id = 0;
  uint32_t _class_id = 0;
};

namespace detail {

template <typename T>
std::true_type is_remote_object(const RemoteObject<T>*);
std::false_type is_remote_object(...);
template <typename T>
T root_class(const RemoteObject<T>*);
}  // namespace detail

// The root class of a class of a service, the T of the RemoteObject<T> it derives from
template <typename T>
using root_class_t = decltype(detail::root_class(std::declval<T*>()));

// Whether a type is a class of a service, which derives from RemoteObject through its root class
template <typename T>
inline constexpr bool is_remote_object_v =
    decltype(detail::is_remote_object(std::declval<T*>()))::value;

template <typename T>
bool operator==(const RemoteObject<T>&, const RemoteObject<T>&);
template <typename T>
std::ostream& operator<<(std::ostream& stream, const RemoteObject<T>& object);

// The identifier of a remote object on the server, e.g. to pass to
// Expression::constant_object. Throws std::invalid_argument for a default-constructed object.
template <typename T>
uint64_t get_object_id(const RemoteObject<T>& object);

template <typename T>
inline RemoteObject<T>::RemoteObject() : _id(0), _default(true) {}

template <typename T>
inline RemoteObject<T>::RemoteObject(const Connection& connection, uint64_t id)
    : _connection(connection), _id(id), _default(false) {}

template <typename T>
inline uint64_t get_object_id(const RemoteObject<T>& object) {
  if (object._default) throw std::invalid_argument("The object is default-constructed");
  return object._id;
}

template <typename T>
inline std::ostream& operator<<(std::ostream& stream, const RemoteObject<T>& object) {
  // The object's own class. Its ids, if it failed to register as memory ran out
  const auto* cls = detail::find_class(object._service_id, object._class_id);
  if (cls != nullptr)
    stream << cls->service << "::" << cls->name;
  else
    stream << object._service_id << ":" << object._class_id;
  stream << "<" << object._id << ">";
  return stream;
}

// Whether an object is an object of the class U, or of a class derived from it. This is the
// object's own class, which the server names it with, when the program has that class. A
// default-constructed object is an object of no class.
template <typename U, typename V>
bool is_a(const V& object) {
  static_assert(is_remote_object_v<U> && is_remote_object_v<V>, "is_a takes classes of a service");
  if (object._default) return false;
  if constexpr (std::is_base_of_v<U, V>) {
    return true;
  } else {
    return detail::derives(object._service_id, object._class_id, U::_krpc_service_id,
                           U::_krpc_class_id)
        .value_or(false);
  }
}

// The object as an object of the class U. Throws std::bad_cast if it is not one, as is_a tells. A
// default-constructed object casts to a default-constructed U.
template <typename U, typename V>
U cast(const V& object) {
  static_assert(std::is_same_v<root_class_t<U>, root_class_t<V>>,
                "cast converts between classes of one hierarchy");
  if (object._default) return U();
  if (!is_a<U>(object)) throw std::bad_cast();
  U result(object._connection, object._id);
  result._service_id = object._service_id;
  result._class_id = object._class_id;
  return result;
}

template <typename T>
inline bool operator==(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return lhs._id == rhs._id;
}

template <typename T>
inline bool operator!=(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return !operator==(lhs, rhs);
}

template <typename T>
inline bool operator<(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return lhs._id < rhs._id;
}

template <typename T>
inline bool operator>(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return operator<(rhs, lhs);
}

template <typename T>
inline bool operator<=(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return !operator>(lhs, rhs);
}

template <typename T>
inline bool operator>=(const RemoteObject<T>& lhs, const RemoteObject<T>& rhs) {
  return !operator<(lhs, rhs);
}

}  // namespace krpc
