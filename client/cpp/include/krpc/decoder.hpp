#pragma once

#include <cstddef>
#include <cstdint>
#include <map>
#include <optional>
#include <set>
#include <string>
#include <tuple>
#include <utility>
#include <vector>

#include "krpc/class_registry.hpp"
#include "krpc/connection.hpp"
#include "krpc/error.hpp"
#include "krpc/krpc.pb.hpp"

namespace google {
namespace protobuf {
class MessageLite;
}
}  // namespace google

namespace krpc {

class Connection;
class Event;
template <typename T>
class RemoteObject;

/** The decoding of values. For generated service code only, outside the client's compatibility
    guarantee. */
namespace decoder {

void decode(double& value, const std::string& data, Connection* connection = nullptr);
void decode(float& value, const std::string& data, Connection* connection = nullptr);
void decode(int32_t& value, const std::string& data, Connection* connection = nullptr);
void decode(int64_t& value, const std::string& data, Connection* connection = nullptr);
void decode(uint32_t& value, const std::string& data, Connection* connection = nullptr);
void decode(uint64_t& value, const std::string& data, Connection* connection = nullptr);
void decode(bool& value, const std::string& data, Connection* connection = nullptr);
void decode(std::string& value, const std::string& data, Connection* connection = nullptr);
void decode(Event& event, const std::string& data, Connection* connection = nullptr);
void decode(google::protobuf::MessageLite& message, const std::string& data,
            Connection* connection = nullptr);

template <typename T>
void decode(RemoteObject<T>& object, const std::string& data, Connection* connection = nullptr);

template <typename... Ts>
void decode(std::tuple<Ts...>& tuple, const std::string& data, Connection* connection = nullptr);

template <typename T>
void decode(std::optional<T>& value, const std::string& data, Connection* connection = nullptr);
template <typename T>
void decode(std::vector<T>& list, const std::string& data, Connection* connection = nullptr);
template <typename T>
void decode(std::set<T>& set, const std::string& data, Connection* connection = nullptr);
template <typename K, typename V>
void decode(std::map<K, V>& dictionary, const std::string& data, Connection* connection = nullptr);

template <typename T>
void decode_item(std::optional<T>& value, const std::string& data, Connection* connection);
template <typename T>
void decode_item(T& value, const std::string& data, Connection* connection);

uint32_t decode_size(const std::string& data);

/** Decode the result of a call. Only a std::optional takes a null result, and a null result for
    any other type throws EncodingError. */
template <typename T>
void decode_result(std::optional<T>& value, const schema::ProcedureResult& result,
                   Connection* connection);
template <typename T>
void decode_result(T& value, const schema::ProcedureResult& result, Connection* connection);

/** Read the size prefix a message is preceded by out of a buffer. Returns false if the buffer
    does not hold a complete prefix yet, leaving size and prefix_length untouched. */
bool decode_size_prefix(const char* data, size_t length, uint32_t* size, size_t* prefix_length);

// An object is an Object message. The object keeps the ids of its own class when the message
// names a class the program has, and those of the declared class otherwise
template <typename T>
inline void decode(RemoteObject<T>& object, const std::string& data, Connection* connection) {
  schema::Object message;
  if (!message.ParseFromString(data)) throw EncodingError("Failed to decode object");
  object._connection = connection != nullptr ? *connection : Connection();
  object._id = message.id();
  object._default = false;
  if (message.service_id() == 0) return;
  auto derived = detail::derives(message.service_id(), message.class_id(), object._service_id,
                                 object._class_id);
  if (!derived.has_value()) return;
  if (!*derived) throw EncodingError("An object is not of the class it is declared as");
  object._service_id = message.service_id();
  object._class_id = message.class_id();
}

template <typename... Ts>
inline void decode(std::tuple<Ts...>& tuple, const std::string& data, Connection* connection) {
  // See the note on the list below for why the message this arrives in is kept between calls.
  static thread_local krpc::schema::Tuple tupleMessage;
  if (!tupleMessage.ParseFromString(data)) throw EncodingError("Failed to decode message");
  // Items past the size of the tuple type are ignored
  if (tupleMessage.items_size() < static_cast<int>(sizeof...(Ts)))
    throw EncodingError("Tuple has too few items");
  int index = 0;
  std::apply(
      [&](Ts&... args) { (decode_item(args, tupleMessage.items(index++), connection), ...); },
      tuple);
}

template <typename T>
inline void decode(std::optional<T>& value, const std::string& data, Connection* connection) {
  // Only called for a present value; a null value is signaled by is_null and leaves the
  // optional empty.
  T inner;
  decode(inner, data, connection);
  value = inner;
}

template <typename T>
inline void decode_result(std::optional<T>& value, const schema::ProcedureResult& result,
                          Connection* connection) {
  if (result.is_null()) {
    value.reset();
    return;
  }
  decode(value, result.value(), connection);
}

template <typename T>
inline void decode_result(T& value, const schema::ProcedureResult& result, Connection* connection) {
  if (result.is_null()) throw EncodingError("A null result for a value that cannot be null");
  decode(value, result.value(), connection);
}

// Decode one of the values a collection or a structure holds, where a nullable position is
// a std::optional.
template <typename T>
inline void decode_item(std::optional<T>& value, const std::string& data, Connection* connection) {
  // The presence bool is one byte, as a bool value always is, and is read from it directly
  // rather than through a copy of it
  if (data.empty()) throw EncodingError("A nullable value carries no presence bool");
  if (data[0] == 0) {
    if (data.size() > 1) throw EncodingError("A null value carries data");
    value.reset();
    return;
  }
  if (data[0] != 1) throw EncodingError("A presence bool is neither 0 nor 1");
  T inner;
  decode(inner, data.substr(1), connection);
  value = inner;
}

template <typename T>
inline void decode_item(T& value, const std::string& data, Connection* connection) {
  decode(value, data, connection);
}

// A collection arrives as a message holding its items, one encoded value each. That message is
// kept between calls: parsing into it reuses the storage the items it held last time have,
// where a message made for the call goes to the allocator for every item and gives it all back
// again. It is one per thread, as the thread that reads stream updates decodes them while the
// program is decoding what it asked for. It is one per element type, which makes it safe to
// reuse: reaching this function again while it is running takes a collection of itself, which
// is not a type that can be written.
template <typename T>
inline void decode(std::vector<T>& list, const std::string& data, Connection* connection) {
  static thread_local krpc::schema::List listMessage;
  if (!listMessage.ParseFromString(data)) throw EncodingError("Failed to decode message");
  list.clear();
  // The number of items is known before any of them are decoded, so the list is given room for
  // all of them up front.
  list.reserve(listMessage.items_size());
  for (int i = 0; i < listMessage.items_size(); i++) {
    T value;
    decode_item(value, listMessage.items(i), connection);
    list.push_back(std::move(value));
  }
}

template <typename T>
inline void decode(std::set<T>& set, const std::string& data, Connection* connection) {
  static thread_local krpc::schema::Set setMessage;
  if (!setMessage.ParseFromString(data)) throw EncodingError("Failed to decode message");
  set.clear();
  for (int i = 0; i < setMessage.items_size(); i++) {
    T value;
    decode(value, setMessage.items(i), connection);
    set.insert(std::move(value));
  }
}

template <typename K, typename V>
inline void decode(std::map<K, V>& dictionary, const std::string& data, Connection* connection) {
  static thread_local krpc::schema::Dictionary dictionaryMessage;
  if (!dictionaryMessage.ParseFromString(data)) throw EncodingError("Failed to decode message");
  dictionary.clear();
  for (int i = 0; i < dictionaryMessage.entries_size(); i++) {
    const schema::DictionaryEntry& entry = dictionaryMessage.entries(i);
    K key;
    V value;
    decode(key, entry.key(), connection);
    decode_item(value, entry.value(), connection);
    dictionary[std::move(key)] = std::move(value);
  }
}

}  // namespace decoder
}  // namespace krpc
