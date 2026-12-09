#pragma once

#include <cstdint>
#include <map>
#include <optional>
#include <set>
#include <stdexcept>
#include <string>
#include <tuple>
#include <utility>
#include <vector>

#include "krpc/krpc.pb.hpp"

namespace google {
namespace protobuf {
class MessageLite;
}
}  // namespace google

namespace krpc {

class Procedure;
template <typename T>
class RemoteObject;

/** The encoding of values. For generated service code only, outside the client's compatibility
    guarantee. */
namespace encoder {

std::string encode(float value);
std::string encode(double value);
std::string encode(int32_t value);
std::string encode(int64_t value);
std::string encode(uint32_t value);
std::string encode(uint64_t value);
std::string encode(bool value);
std::string encode(const char* value);
std::string encode(const std::string& value);
std::string encode(const google::protobuf::MessageLite& message);
std::string encode(const Procedure& procedure);
template <typename T>
std::string encode(const RemoteObject<T>& object);

template <typename T>
std::string encode(const std::vector<T>& list);
template <typename K, typename V>
std::string encode(const std::map<K, V>& dictionary);
template <typename T>
std::string encode(const std::set<T>& set);

template <typename... Ts>
std::string encode(const std::tuple<Ts...>& tuple);

template <typename T>
std::string encode_item(const std::optional<T>& value);
template <typename T>
std::string encode_item(const T& value);

std::string encode_message_with_size(const google::protobuf::MessageLite& message);
/** Encode a message, preceded by its size, into data. Reuses whatever data has already
    allocated, for a caller that encodes one message after another. */
void encode_message_with_size(const google::protobuf::MessageLite& message, std::string* data);

// An object as an Object message. A client sends the id alone, as the server's object store holds
// the class of each object
template <typename T>
inline std::string encode(const RemoteObject<T>& object) {
  if (object._default) throw std::invalid_argument("The object is default-constructed");
  schema::Object message;
  message.set_id(object._id);
  return message.SerializeAsString();
}

// A collection is sent as a message holding its items, one encoded value each. That message is
// kept between calls: clearing it reuses the storage the items it held last time have, where a
// message made for the call goes to the allocator for every item and gives it all back again.
// It is one per thread, as a stream is added from the thread that reads stream updates while
// the program is making calls of its own. It is one per element type, which makes it safe to
// reuse: reaching this function again while it is running takes a collection of itself, which
// is not a type that can be written.
template <typename T>
inline std::string encode(const std::vector<T>& list) {
  static thread_local krpc::schema::List listMessage;
  listMessage.Clear();
  for (typename std::vector<T>::const_iterator x = list.begin(); x != list.end(); ++x)
    listMessage.add_items(encode_item(*x));
  return encode(listMessage);
}

template <typename K, typename V>
inline std::string encode(const std::map<K, V>& dictionary) {
  static thread_local krpc::schema::Dictionary dictionaryMessage;
  dictionaryMessage.Clear();
  for (typename std::map<K, V>::const_iterator x = dictionary.begin(); x != dictionary.end(); ++x) {
    schema::DictionaryEntry* entry = dictionaryMessage.add_entries();
    entry->set_key(encode(x->first));
    entry->set_value(encode_item(x->second));
  }
  return encode(dictionaryMessage);
}

template <typename T>
inline std::string encode(const std::set<T>& set) {
  static thread_local krpc::schema::Set setMessage;
  setMessage.Clear();
  for (typename std::set<T>::const_iterator x = set.begin(); x != set.end(); ++x)
    setMessage.add_items(encode(*x));
  return encode(setMessage);
}

template <typename... Ts>
inline std::string encode(const std::tuple<Ts...>& tuple) {
  // See the note on the list above for why the message this is sent in is kept between calls.
  static thread_local krpc::schema::Tuple tupleMessage;
  tupleMessage.Clear();
  // The message is not captured: it lives for the thread, not for this call.
  std::apply([](const Ts&... args) { (tupleMessage.add_items(encode_item(args)), ...); }, tuple);
  return encode(tupleMessage);
}

// Encode one of the values a collection or a structure holds. A nullable position is a
// std::optional, and carries a presence bool before its value.
template <typename T>
inline std::string encode_item(const std::optional<T>& value) {
  if (!value) return encode(false);
  return encode(true) + encode(*value);
}

template <typename T>
inline std::string encode_item(const T& value) {
  return encode(value);
}

// An encoded argument value together with whether the argument is null. A null argument
// is signaled by is_null on the wire and leaves the value field unset.
struct Value {
  std::string value;
  bool is_null;
  // Implicit so a plain encoded value (the common, non-null case) becomes a Value.
  Value(std::string value) : value(std::move(value)), is_null(false) {}
  static Value null() {
    Value value("");
    value.is_null = true;
    return value;
  }
};

// Encode an argument of a call, which is a slot. A slot carries its null in is_null beside
// the encoded bytes, so a null is sent as no value at all.
template <typename T>
inline Value encode_arg(const std::optional<T>& value) {
  if (!value) return Value::null();
  return Value(encode(*value));
}

template <typename T>
inline Value encode_arg(const T& value) {
  return Value(encode(value));
}

}  // namespace encoder
}  // namespace krpc
