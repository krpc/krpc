#include "krpc/transport.hpp"

#include <google/protobuf/message_lite.h>

#include <algorithm>
#include <asio/buffer.hpp>
#include <asio/connect.hpp>
#include <asio/error.hpp>
#include <asio/error_code.hpp>
#include <asio/local/stream_protocol.hpp>
#include <asio/steady_timer.hpp>
#include <asio/system_error.hpp>
#include <asio/write.hpp>
#include <climits>
#include <cstdint>
#include <exception>
#include <memory>
#include <new>
#include <optional>
#include <ostream>
#include <stdexcept>
#include <string>
#include <utility>

#include "krpc/decoder.hpp"
#include "krpc/error.hpp"
#include "krpc/write_fault.hpp"

#ifndef _WIN32
#include <poll.h>
#endif

namespace krpc {

Transport::Transport() : socket(io_context) {}

TCPIPTransport::TCPIPTransport(const std::string& address, unsigned int port,
                               std::optional<std::chrono::milliseconds> timeout)
    : address(address), port(port), timeout(timeout), resolver(io_context) {}

// The socket is protocol agnostic, so it is connected through an endpoint of the same kind,
// which holds the address of any protocol as the system lays it out. The socket takes its
// protocol from the endpoint it is connected to, so nothing here is specific to one.
static void connect_generic(asio::generic::stream_protocol::socket& socket,
                            const asio::generic::stream_protocol::endpoint& endpoint) {
  socket.connect(endpoint);
}

// Connect, giving up once the deadline has passed. A network that drops a connection attempt
// instead of refusing it otherwise leaves the caller waiting indefinitely.
static void connect_generic(asio::io_context& io_context,
                            asio::generic::stream_protocol::socket& socket,
                            const asio::generic::stream_protocol::endpoint& endpoint,
                            std::chrono::steady_clock::time_point deadline) {
  bool timed_out = false;
  asio::steady_timer timer(socket.get_executor());
  timer.expires_at(deadline);
  timer.async_wait([&timed_out](const asio::error_code& error) {
    if (!error) timed_out = true;
  });

  bool connect_complete = false;
  asio::error_code connect_error;
  socket.async_connect(endpoint,
                       [&connect_complete, &connect_error](const asio::error_code& error) {
                         connect_error = error;
                         connect_complete = true;
                       });

  io_context.restart();
  while (io_context.run_one()) {
    if (connect_complete)
      timer.cancel();
    else if (timed_out)
      socket.cancel();
  }

  // A socket left half open belongs to a connection that was never made
  if (timed_out) {
    socket.close();
    throw asio::system_error(asio::error::timed_out);
  }
  if (connect_error) throw asio::system_error(connect_error);
}

void TCPIPTransport::connect() {
  std::ostringstream port_str;
  port_str << port;
  auto endpoints = resolver.resolve(asio::ip::tcp::v4(), address, port_str.str());
  // Each address the name resolved to is tried in turn, so a host that has more than one is
  // reached through whichever of them answers, and the failure reported when none of them does
  // is the one from the last address tried. The timeout is what connecting is given as a
  // whole, so they share one deadline.
  auto deadline =
      std::chrono::steady_clock::now() + timeout.value_or(std::chrono::milliseconds::zero());
  std::exception_ptr failure;
  for (auto& endpoint : endpoints) {
    try {
      if (!timeout)
        connect_generic(socket, endpoint.endpoint());
      else
        connect_generic(io_context, socket, endpoint.endpoint(), deadline);
    } catch (...) {
      // A socket opened for an address that did not answer is closed before the next address
      // is tried, as connecting one that is already open is an error.
      if (socket.is_open()) socket.close();
      failure = std::current_exception();
      continue;
    }
    // A message is sent as soon as it is written, so holding a write back to coalesce it with a
    // later one can only add latency.
    socket.set_option(asio::ip::tcp::no_delay(true));
    return;
  }
  if (failure) std::rethrow_exception(failure);
  throw ConnectionError("could not resolve " + address);
}

LocalTransport::LocalTransport(const std::string& path) : path(path) {}

void LocalTransport::connect() {
  // A path too long for the socket address is the only error building the endpoint throws
  asio::local::stream_protocol::endpoint endpoint;
  try {
    endpoint = asio::local::stream_protocol::endpoint(path);
  } catch (const asio::system_error& exn) {
    throw std::invalid_argument("The local socket path is too long: " + std::string(exn.what()));
  }
  // The generic endpoint copies the address in as raw bytes, which the analyzer cannot follow, so
  // it takes the address family it later reads back to be uninitialized.
  // NOLINTNEXTLINE(clang-analyzer-core.uninitialized.UndefReturn)
  connect_generic(socket, endpoint);
}

void Transport::close() {
  // A connection that was never opened, or has already been closed, has no socket to close
  if (socket.is_open()) socket.close();
  // Bytes read but not consumed belong to a connection that is gone, so they are dropped
  // and not handed out by a later read
  filled = 0;
  consumed = 0;
}

void Transport::shutdown_send() {
  try {
    socket.shutdown(asio::socket_base::shutdown_send);
  } catch (const asio::system_error&) {  // NOLINT(bugprone-empty-catch)
    // A connection that has already closed has nothing to shut down
  }
}

void Transport::shutdown_both() {
  try {
    socket.shutdown(asio::socket_base::shutdown_both);
  } catch (const asio::system_error&) {  // NOLINT(bugprone-empty-catch)
    // A connection that has already closed has nothing to shut down
  }
}

void Transport::send(const char* data, size_t length) {
  detail::reach_write_fault();
  asio::write(socket, asio::buffer(data, length));
}

void Transport::send(const std::string& data) {
  detail::reach_write_fault();
  asio::write(socket, asio::buffer(data));
}

std::string Transport::receive_message() {
  auto [data, size] = this->buffered_message();
  return std::string(data, size);
}

void Transport::receive_message(google::protobuf::MessageLite& message) {
  auto [data, size] = this->buffered_message();
  if (!message.ParseFromArray(data, static_cast<int>(size)))
    throw EncodingError("Failed to decode message");
}

void Transport::receive_message(google::protobuf::MessageLite& message,
                                std::chrono::milliseconds timeout,
                                std::chrono::milliseconds stall_timeout) {
  auto [data, size] = this->buffered_message(timeout, stall_timeout);
  if (!message.ParseFromArray(data, static_cast<int>(size)))
    throw EncodingError("Failed to decode message");
}

bool Transport::wait_readable(std::chrono::milliseconds timeout) {
  return poll(timeout == std::chrono::milliseconds::zero()
                  ? -1
                  : static_cast<int>(std::min<int64_t>(timeout.count(), INT_MAX)));
}

bool Transport::poll(int milliseconds) {
  // A failed wait counts as readable, and the read that follows finds the failure
#ifdef _WIN32
  WSAPOLLFD fd = {socket.native_handle(), POLLRDNORM, 0};
  return WSAPoll(&fd, 1, milliseconds) != 0;
#else
  pollfd fd = {socket.native_handle(), POLLIN, 0};
  return ::poll(&fd, 1, milliseconds) != 0;
#endif
}

bool Transport::message_buffered() const {
  uint32_t size = 0;
  size_t prefix_length = 0;
  try {
    return decoder::decode_size_prefix(buffer.data() + consumed, available(), &size,
                                       &prefix_length) &&
           available() >= prefix_length + size;
  } catch (const EncodingError&) {
    // Read as a message, so that the read reports it
    return true;
  }
}

bool Transport::discard(std::chrono::milliseconds timeout) {
  filled = 0;
  consumed = 0;
  try {
    return fill(timeout);
  } catch (const std::exception&) {
    return false;
  }
}

std::pair<const char*, size_t> Transport::buffered_message(
    std::chrono::milliseconds timeout, std::chrono::milliseconds stall_timeout) {
  // Read until the buffer holds a size prefix and the whole message it describes. A message
  // longer than a read is read through the buffer as well: the extra copy costs one memcpy,
  // where reading its body straight into its own storage costs a system call every time.
  auto deadline = std::chrono::steady_clock::now() + timeout;
  // A read with nothing partly received blocks, and only a partial message is timed. Without a
  // timeout that costs no timer.
  auto wait = [&]() {
    // The stall clock runs from the last byte received, which an earlier read may have taken
    auto limit = std::chrono::milliseconds::zero();
    if (available() > 0 && stall_timeout != std::chrono::milliseconds::zero()) {
      limit = stall_timeout - std::chrono::duration_cast<std::chrono::milliseconds>(
                                  std::chrono::steady_clock::now() - progress);
      if (limit < std::chrono::milliseconds(1)) limit = std::chrono::milliseconds(1);
    }
    bool stall = limit != std::chrono::milliseconds::zero();
    if (timeout != std::chrono::milliseconds::zero()) {
      auto remaining = std::chrono::duration_cast<std::chrono::milliseconds>(
          deadline - std::chrono::steady_clock::now());
      if (remaining < std::chrono::milliseconds(1)) remaining = std::chrono::milliseconds(1);
      if (limit == std::chrono::milliseconds::zero() || remaining < limit) {
        limit = remaining;
        stall = false;
      }
    }
    if (limit == std::chrono::milliseconds::zero()) {
      this->fill();
    } else if (!this->fill(limit)) {
      if (stall) throw TimeoutError("A message from the server stalled");
      throw TimeoutError("Timed out waiting for data from the server");
    }
  };
  uint32_t size = 0;
  size_t prefix_length = 0;
  while (!decoder::decode_size_prefix(buffer.data() + consumed, available(), &size, &prefix_length))
    wait();
  while (available() < prefix_length + size) wait();
  consumed += prefix_length;
  const char* message = buffer.data() + consumed;
  consumed += size;
  return {message, size};
}

void Transport::fill() {
  // Move what is left to the front, so the buffer does not grow with every read. In the
  // ordinary case nothing is left and this moves nothing.
  if (consumed > 0) {
    std::memmove(buffer.data(), buffer.data() + consumed, available());
    filled -= consumed;
    consumed = 0;
  }
  if (buffer.size() - filled < READ_SIZE) buffer.resize(filled + READ_SIZE);
  filled += socket.read_some(asio::buffer(&buffer[filled], buffer.size() - filled));
  progress = std::chrono::steady_clock::now();
}

bool Transport::fill(std::chrono::milliseconds timeout) {
  if (consumed > 0) {
    std::memmove(buffer.data(), buffer.data() + consumed, available());
    filled -= consumed;
    consumed = 0;
  }
  if (buffer.size() - filled < READ_SIZE) buffer.resize(filled + READ_SIZE);

  size_t read = 0;
  bool timer_complete = false;
  asio::steady_timer timer(socket.get_executor());
  timer.expires_after(timeout);
  timer.async_wait([&timer_complete](const asio::error_code& error) {
    if (!error) timer_complete = true;
  });

  bool read_complete = false;
  asio::error_code read_error;
  socket.async_read_some(
      asio::buffer(&buffer[filled], buffer.size() - filled),
      [&read, &read_complete, &read_error](const asio::error_code& error, size_t length) {
        read = length;
        read_error = error;
        read_complete = true;
      });

  io_context.restart();
  while (io_context.run_one()) {
    if (read_complete)
      timer.cancel();
    else if (timer_complete)
      socket.cancel();
  }

  if (read == 0 && read_error) {
    if (read_error == asio::error::operation_aborted) return false;
    throw asio::system_error(read_error);
  }
  filled += read;
  if (read > 0) progress = std::chrono::steady_clock::now();
  return read > 0;
}

}  // namespace krpc
