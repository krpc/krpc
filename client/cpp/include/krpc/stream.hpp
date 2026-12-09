#pragma once

#include <algorithm>
#include <exception>
#include <functional>
#include <limits>
#include <map>
#include <memory>
#include <mutex>
#include <stdexcept>
#include <string>
#include <type_traits>
#include <utility>

#include "krpc/condition.hpp"
#include "krpc/connection.hpp"
#include "krpc/decoder.hpp"
#include "krpc/error.hpp"
#include "krpc/krpc.pb.hpp"
#include "krpc/stream_impl.hpp"

namespace krpc {

namespace function_stream_detail {
struct function_streams;
}  // namespace function_stream_detail

namespace stream_detail {
/** The callback of a stream with values of type T, which takes no argument for void. */
template <typename T>
struct callback {
  typedef std::function<void(T)> type;
};
template <>
struct callback<void> {
  typedef std::function<void()> type;
};
}  // namespace stream_detail

/**
 * A stream. A Stream<void> is a stream of a call or function with no value, which runs on
 * each update for its effects. Calling it returns nothing, and its callbacks take no argument.
 */
template <typename T>
class Stream {
 public:
  Stream();
  /** A stream of a call. For generated service code only, outside the client's compatibility
      guarantee. */
  Stream(Connection& connection, const schema::ProcedureCall& call);
  Stream(const Stream<T>& other);
  Stream(Stream<T>&& other) noexcept;
  Stream<T>& operator=(const Stream<T>& other);
  Stream<T>& operator=(Stream<T>&& other) noexcept;
  ~Stream();
  /** The rate of the stream, in Hertz. Zero if the rate is unlimited. */
  float rate();
  /** Set the rate of the stream, in Hertz. Zero if the rate is unlimited. */
  void set_rate(float value);
  /** Get the most recent value for this stream. Blocks until the first value arrives. Throws
      the exception that ended the stream, if it has ended. */
  T operator()();
  /** Condition variable that is notified when the stream updates. Every copy of the stream
      object shares it. */
  Condition& get_condition() const;
  /** Lock on the condition's mutex. Each stream object has its own lock, used by one thread,
      and the mutex is re-entrant. */
  std::unique_lock<RecursiveMutex>& get_condition_lock() const;
  /** Lock the condition's mutex, which every copy of the stream object shares */
  void acquire();
  /** Unlock the condition's mutex, which every copy of the stream object shares */
  void release();
  /** Wait until the next stream update, or for at most timeout seconds. Returns true if the
      stream updated, and false on a timeout. Throws the exception that ended the stream, if it
      ends before or during the wait. Throws std::invalid_argument for a negative or NaN
      timeout. */
  bool wait(double timeout = std::numeric_limits<double>::infinity());
  typedef typename stream_detail::callback<T>::type Callback;
  /**
   * Add a callback that is invoked whenever the stream is updated. It is invoked straight
   * away with the value the stream already has, if any. An error from the stream does not
   * invoke the callback. Calling the stream throws it. Returns an integer tag for the
   * callback which uniquely identifies it, and allows it to be removed using remove_callback()
   */
  int add_callback(const Callback& callback);
  /** Remove a callback, based on its tag */
  void remove_callback(int tag);
  typedef std::function<void(std::exception_ptr)> EndCallback;
  /**
   * Add a callback that is invoked once when the stream ends, with the exception that ended
   * it. It is invoked straight away if the stream has already ended. Returns an integer tag
   * for the callback, which allows it to be removed using remove_end_callback()
   */
  int add_end_callback(const EndCallback& callback);
  /** Remove an end callback, based on its tag */
  void remove_end_callback(int tag);
  /** Remove the stream from the server, for every copy of the stream object. Another stream
      added for the same call stays live. */
  void remove();
  bool operator==(const Stream<T>& rhs) const;
  bool operator!=(const Stream<T>& rhs) const;
  explicit operator bool() const;

 private:
  friend class Event;
  friend struct function_stream_detail::function_streams;
  /** The stream with an id the server gave, such as the stream of an event. */
  Stream(Connection& connection, uint64_t id);
  /** A stream whose value is an error when null, for a template type that cannot hold a null. */
  Stream(Connection& connection, uint64_t id, bool null_is_an_error);
  std::shared_ptr<StreamImpl> impl;
  // Declared after impl, so that it releases the mutex before the stream can be destroyed
  mutable std::unique_lock<RecursiveMutex> lock;
  bool null_is_an_error = false;
  /** Release the lock, unlocking the mutex only if this thread holds it. */
  void drop_lock();
  std::unique_lock<RecursiveMutex> make_lock() const;
  void check_exists() const;
  static T decode_value(const std::string& data, bool is_null, bool null_is_an_error,
                        Connection* connection);
};

template <typename T>
inline Stream<T>::Stream() : impl(nullptr) {}

template <typename T>
inline Stream<T>::Stream(Connection& connection, const schema::ProcedureCall& call)
    : impl(connection.add_stream(call)), lock(make_lock()) {}

template <typename T>
inline Stream<T>::Stream(Connection& connection, uint64_t id)
    : impl(connection.get_stream(id)), lock(make_lock()) {}

template <typename T>
inline Stream<T>::Stream(Connection& connection, uint64_t id, bool null_is_an_error)
    : impl(connection.get_stream(id)), lock(make_lock()), null_is_an_error(null_is_an_error) {}

template <typename T>
inline Stream<T>::Stream(const Stream<T>& other)
    : impl(other.impl), lock(make_lock()), null_is_an_error(other.null_is_an_error) {}

template <typename T>
inline Stream<T>::Stream(Stream<T>&& other) noexcept
    : impl(std::move(other.impl)),
      lock(std::move(other.lock)),
      null_is_an_error(other.null_is_an_error) {}

template <typename T>
inline Stream<T>::~Stream() {
  drop_lock();
}

template <typename T>
inline Stream<T>& Stream<T>::operator=(const Stream<T>& other) {
  if (this == &other) return *this;
  // Released before the stream it locks can be destroyed
  drop_lock();
  impl = other.impl;
  lock = make_lock();
  null_is_an_error = other.null_is_an_error;
  return *this;
}

template <typename T>
inline Stream<T>& Stream<T>::operator=(Stream<T>&& other) noexcept {
  if (this == &other) return *this;
  // Released before the stream it locks can be destroyed
  drop_lock();
  lock = std::move(other.lock);
  impl = std::move(other.impl);
  null_is_an_error = other.null_is_an_error;
  return *this;
}

template <typename T>
inline void Stream<T>::drop_lock() {
  detail::release_if_held_elsewhere(&lock);
  lock = std::unique_lock<RecursiveMutex>();
}

template <typename T>
inline std::unique_lock<RecursiveMutex> Stream<T>::make_lock() const {
  if (!impl) return std::unique_lock<RecursiveMutex>();
  return std::unique_lock<RecursiveMutex>(impl->get_condition_mutex(), std::defer_lock);
}

template <typename T>
inline float Stream<T>::rate() {
  check_exists();
  return impl->rate();
}

template <typename T>
inline void Stream<T>::set_rate(float value) {
  check_exists();
  impl->set_rate(value);
}

template <typename T>
inline T Stream<T>::operator()() {
  check_exists();
  if (!impl->has_updated()) {
    std::lock_guard<RecursiveMutex> held(impl->get_condition_mutex());
    while (!impl->has_updated() && !impl->has_ended()) impl->get_condition().wait();
  }
  bool is_null = false;
  auto data = impl->get_data(&is_null);
  return decode_value(data, is_null, null_is_an_error, impl->get_connection());
}

template <typename T>
inline T Stream<T>::decode_value(const std::string& data, bool is_null, bool null_is_an_error,
                                 Connection* connection) {
  if constexpr (std::is_void_v<T>) {
    return;
  } else {
    // A null value is signaled out-of-band by is_null, and leaves the value default
    // constructed, which for a nullable stream is an empty optional. The server sends null
    // only for a nullable type, so an enumeration value is always decoded.
    T value{};  // NOLINT(bugprone-invalid-enum-default-initialization)
    if (is_null) {
      if (null_is_an_error)
        throw EncodingError(
            "The function produced a null value; use a std::optional for the result");
      return value;
    }
    // Unqualified, so that argument dependent lookup finds the overload for a type a
    // service defines at the point this template is used
    using decoder::decode;
    decode(value, data, connection);
    return value;
  }
}

template <typename T>
inline Condition& Stream<T>::get_condition() const {
  check_exists();
  return impl->get_condition();
}

template <typename T>
inline std::unique_lock<RecursiveMutex>& Stream<T>::get_condition_lock() const {
  check_exists();
  return lock;
}

template <typename T>
inline void Stream<T>::acquire() {
  check_exists();
  impl->get_condition_mutex().lock();
}

template <typename T>
inline void Stream<T>::release() {
  check_exists();
  impl->get_condition_mutex().unlock();
}

template <typename T>
inline bool Stream<T>::wait(double timeout) {
  check_exists();
  bool holder = impl->get_condition_mutex().held_by_this_thread();
  std::lock_guard<RecursiveMutex> held(impl->get_condition_mutex());
  if (!holder && impl->has_ended()) impl->announce_ending();
  impl->throw_if_ended();
  // An ending that arrived while this thread held the condition is read as an update
  bool pending_ending = impl->has_ended();
  // Past the value this thread last read, which can be one not yet announced
  auto version = std::max(impl->get_announced_version(), impl->get_seen_version());
  return impl->wait(timeout, [this, version, pending_ending] {
    return impl->get_announced_version() > version ||
           (pending_ending && impl->is_ending_announced());
  });
}

template <typename T>
inline int Stream<T>::add_callback(const Callback& callback) {
  check_exists();
  // Captures no handle, as the handle can be moved or destroyed while the callback is added
  auto callback_wrapper = [connection = impl->get_connection(), null_is_an_error = null_is_an_error,
                           callback](const std::string& data, bool is_null) {
    if constexpr (std::is_void_v<T>) {
      (void)null_is_an_error;
      callback();
    } else {
      auto value = [&]() {
        try {
          return decode_value(data, is_null, null_is_an_error, connection);
        } catch (const std::exception& exn) {
          throw CallbackDecodeError(exn.what());
        }
      }();
      callback(std::move(value));
    }
  };
  return impl->add_callback(callback_wrapper);
}

template <typename T>
inline void Stream<T>::remove_callback(int tag) {
  check_exists();
  impl->remove_callback(tag);
}

template <typename T>
inline int Stream<T>::add_end_callback(const EndCallback& callback) {
  check_exists();
  return impl->add_end_callback(callback);
}

template <typename T>
inline void Stream<T>::remove_end_callback(int tag) {
  check_exists();
  impl->remove_end_callback(tag);
}

template <typename T>
inline void Stream<T>::remove() {
  if (!impl) return;
  impl->remove();
}

template <typename T>
inline bool Stream<T>::operator==(const Stream<T>& rhs) const {
  if (!impl) return !rhs.impl;
  if (!rhs.impl) return false;
  return impl->get_id() == rhs.impl->get_id();
}

template <typename T>
inline bool Stream<T>::operator!=(const Stream<T>& rhs) const {
  if (!impl) return rhs.impl.operator bool();
  if (!rhs.impl) return true;
  return impl->get_id() != rhs.impl->get_id();
}

template <typename T>
Stream<T>::operator bool() const {
  return impl.operator bool();
}

template <typename T>
inline void Stream<T>::check_exists() const {
  if (!impl) throw StreamError("Stream does not exist or was removed");
}

}  // namespace krpc
