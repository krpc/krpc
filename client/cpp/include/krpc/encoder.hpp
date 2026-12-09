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

#include "krpc/codec_message.hpp"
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

// A collection is sent as a message holding its items, one encoded value each
template <typename T>
inline std::string encode(const std::vector<T>& list) {
  CodecMessage<schema::List> message;
  for (typename std::vector<T>::const_iterator x = list.begin(); x != list.end(); ++x)
    message->add_items(encode_item(*x));
  return encode(*message);
}

template <typename K, typename V>
inline std::string encode(const std::map<K, V>& dictionary) {
  CodecMessage<schema::Dictionary> message;
  for (typename std::map<K, V>::const_iterator x = dictionary.begin(); x != dictionary.end(); ++x) {
    schema::DictionaryEntry* entry = message->add_entries();
    entry->set_key(encode(x->first));
    entry->set_value(encode_item(x->second));
  }
  return encode(*message);
}

template <typename T>
inline std::string encode(const std::set<T>& set) {
  CodecMessage<schema::Set> message;
  for (typename std::set<T>::const_iterator x = set.begin(); x != set.end(); ++x)
    message->add_items(encode(*x));
  return encode(*message);
}

template <typename... Ts>
inline std::string encode(const std::tuple<Ts...>& tuple) {
  CodecMessage<schema::Tuple> message;
  std::apply([&message](const Ts&... args) { (message->add_items(encode_item(args)), ...); },
             tuple);
  return encode(*message);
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
