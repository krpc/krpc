#include "krpc/connection.hpp"

#include <exception>
#include <locale>
#include <memory>
#include <optional>
#include <sstream>
#include <stdexcept>
#include <string>
#include <string_view>
#include <utility>
#include <vector>

#include "krpc/decoder.hpp"
#include "krpc/encoder.hpp"
#include "krpc/error.hpp"
#include "krpc/internal_procedures.hpp"
#include "krpc/services/krpc.hpp"
#include "krpc/session.hpp"
#include "krpc/stream_manager.hpp"
#include "krpc/transport.hpp"

namespace krpc {

class StreamImpl;

namespace {

constexpr unsigned int PROTOCOL_VERSION = 3;

/** A duration as a number of seconds, e.g. "5 seconds" or "0.5 seconds". */
std::string format_seconds(std::chrono::milliseconds duration) {
  std::ostringstream out;
  out.imbue(std::locale::classic());
  out << static_cast<double>(duration.count()) / 1000.0
      << (duration == std::chrono::seconds(1) ? " second" : " seconds");
  return out.str();
}

/** The timeout. Throws std::invalid_argument for a timeout that is not positive. */
std::optional<std::chrono::milliseconds> checked_timeout(
    std::optional<std::chrono::milliseconds> timeout, const std::string& name) {
  if (timeout && timeout->count() <= 0)
    throw std::invalid_argument("The " + name + " timeout must be positive, or std::nullopt");
  return timeout;
}

/** Send the connection request, and check the server's response to it. */
void handshake(Transport* transport, const std::string& name, std::chrono::milliseconds timeout) {
  schema::Message request;
  request.mutable_connection_request()->set_client_name(name);
  request.mutable_connection_request()->set_protocol_version(PROTOCOL_VERSION);
  schema::Message message;
  try {
    transport->send(encoder::encode_message_with_size(request));
    // The stall timeout applies from the next message
    transport->receive_message(message, timeout, std::chrono::milliseconds::zero());
  } catch (const TimeoutError&) {
    throw ConnectionError("The server did not answer the connection request within " +
                          format_seconds(timeout));
  } catch (const EncodingError&) {
    throw ConnectionError("Failed to parse the server's response to the connection request");
  } catch (const std::exception& exn) {
    std::throw_with_nested(ConnectionError(std::string("Connection failed: ") + exn.what()));
  }
  if (message.has_disconnect()) {
    const auto& disconnect = message.disconnect();
    auto reason = schema::Disconnect::Reason_Name(disconnect.reason());
    auto text = "The server ended the connection (" + reason + ")";
    if (!disconnect.message().empty()) text += ": " + disconnect.message();
    throw ConnectionError(text, "", reason);
  }
  if (!message.has_connection_response())
    throw ConnectionError(
        message.content_case() == schema::Message::CONTENT_NOT_SET
            ? "Expected a response to the connection request, got a message of an unknown kind"
            : "Expected a response to the connection request, got another message");
  const auto& response = message.connection_response();
  if (response.status() != schema::ConnectionResponse::OK) {
    auto status = schema::ConnectionResponse::Status_Name(response.status());
    auto text = "The server refused the connection (" + status + ")";
    if (!response.message().empty()) text += ": " + response.message();
    throw ConnectionError(text, status);
  }
  if (response.protocol_version() != PROTOCOL_VERSION)
    throw ConnectionError("The server does not support protocol version " +
                          std::to_string(PROTOCOL_VERSION) +
                          ". Use a client from the same kRPC release as the server.");
}

}  // namespace

struct Connection::State {
  // Guards listed
  std::mutex lock;
  // The procedures that return a new stream or event, from the server's list of services, keyed
  // by service and procedure name
  bool has_listed = false;
  ReturnsByProcedure listed;
  std::shared_ptr<detail::ExceptionThrowers> throwers =
      std::make_shared<detail::ExceptionThrowers>();
  // Guards function_return_types and function_parameter_types
  std::mutex function_types_lock;
  std::map<uint64_t, schema::Type> function_return_types;
  std::map<uint64_t, std::vector<schema::Type>> function_parameter_types;
  // Declared last, so that it is destroyed first. The last release closes the connection.
  std::shared_ptr<StreamManager> stream_manager;
};

Connection::Connection(const std::string& name, const std::string& address, unsigned int port,
                       std::optional<std::chrono::milliseconds> timeout,
                       std::optional<std::chrono::milliseconds> handshake_timeout,
                       std::optional<std::chrono::milliseconds> stall_timeout)
    : Connection(
          name,
          std::make_shared<TCPIPTransport>(address, port, checked_timeout(timeout, "connect")),
          handshake_timeout, stall_timeout) {}

Connection::Connection(const std::string& name, const std::shared_ptr<Transport>& transport,
                       std::optional<std::chrono::milliseconds> handshake_timeout,
                       std::optional<std::chrono::milliseconds> stall_timeout)
    : state(std::make_shared<State>()) {
  // The handshake and the session take zero as no limit
  auto handshake_limit =
      checked_timeout(handshake_timeout, "handshake").value_or(std::chrono::milliseconds::zero());
  auto stall_limit =
      checked_timeout(stall_timeout, "stall").value_or(std::chrono::milliseconds::zero());
  try {
    transport->connect();
  } catch (const ConnectionError&) {
    throw;
  } catch (const std::invalid_argument&) {
    throw;
  } catch (const std::exception& exn) {
    std::throw_with_nested(
        ConnectionError(std::string("Failed to connect to the server: ") + exn.what()));
  }
  try {
    handshake(transport.get(), name, handshake_limit);
  } catch (...) {
    transport->close();
    throw;
  }
  state->stream_manager = StreamManager::create(state->throwers, transport, stall_limit);
  // Constructing the KRPC service registers its exception types
  services::KRPC krpc_service(*this);
}

void Connection::close() {
  if (state) state->stream_manager->close();
}

schema::ProcedureResult Connection::invoke(const schema::Request& request) {
  return this->send_request(request);
}

schema::ProcedureResult Connection::invoke(const schema::ProcedureCall& call) {
  schema::Request request;
  // Copied because the call is received by const reference and a Request owns its calls, so it
  // cannot be moved in. CopyFrom also stays correct if ProcedureCall gains fields.
  request.add_calls()->CopyFrom(call);
  return this->send_request(std::move(request));
}

schema::ProcedureResult Connection::invoke(std::string_view service, std::string_view procedure,
                                           const std::vector<encoder::Value>& args) {
  return this->send_request(build_request(service, procedure, args));
}

schema::ProcedureResult Connection::invoke(std::string_view service, std::string_view procedure,
                                           const std::vector<encoder::Value>& args,
                                           Returns returns) {
  return this->send_request(build_request(service, procedure, args), &returns);
}

// Send a request and return the result it is answered by. The reader registers a stream or an
// event a call adds before it reads the stream's first update.
schema::ProcedureResult Connection::send_request(schema::Request request, const Returns* returns) {
  check_connected();
  std::vector<Session::Adds> adds;
  auto to_adds = [](Returns value) {
    return value == Returns::value ? Session::Adds::nothing : Session::Adds::stream;
  };
  if (returns != nullptr) {
    adds.push_back(to_adds(*returns));
  } else {
    // Looked up before the request is sent, as listing the services makes a call of its own
    for (const auto& call : request.calls())
      adds.push_back(to_adds(lookup_returns(call.service(), call.procedure())));
  }
  auto response = state->stream_manager->get_session().call(std::move(request), std::move(adds));

  if (response.has_error()) state->throwers->throw_exception(response.error());

  schema::ProcedureResult result = std::move(*response.mutable_results(0));

  if (result.has_error()) state->throwers->throw_exception(result.error());
  if (result.is_null() && !result.value().empty()) throw EncodingError("A null result has a value");

  return result;
}

// What a procedure returns, from the server's list of services, which is fetched by the first
// call.
Connection::Returns Connection::lookup_returns(const std::string& service,
                                               const std::string& procedure) {
  bool listed;
  {
    std::lock_guard<std::mutex> lock_guard(state->lock);
    listed = state->has_listed;
  }
  // Fetched without the lock held, so threads racing on the first call each fetch the list
  ReturnsByProcedure fetched;
  if (!listed) fetched = list_returns();
  std::lock_guard<std::mutex> lock_guard(state->lock);
  // Listed once, even if the listing fails
  if (!state->has_listed) {
    state->has_listed = true;
    state->listed = std::move(fetched);
  }
  auto returns = state->listed.find(std::make_pair(service, procedure));
  return returns == state->listed.end() ? Returns::value : returns->second;
}

// The procedures the server lists that return a new event
Connection::ReturnsByProcedure Connection::list_returns() {
  ReturnsByProcedure result;
  schema::Response response;
  try {
    response = state->stream_manager->get_session().call(build_request("KRPC", "GetServices"), {});
  } catch (const ConnectionError&) {
    return result;
  }
  if (response.has_error() || response.results_size() == 0 || response.results(0).has_error())
    return result;
  std::string data;
  try {
    decoder::decode(data, response.results(0).value());
  } catch (const EncodingError&) {
    return result;
  }
  schema::Services services;
  if (!services.ParseFromString(data)) return result;
  for (const auto& service : services.services()) {
    auto add = [&](const std::string& procedure, const schema::Type& type) {
      if (type.code() == schema::Type::EVENT)
        result[std::make_pair(service.name(), procedure)] = Returns::stream;
    };
    auto add_members = [&](const auto& methods, const auto& properties) {
      for (const auto& method : methods) add(method.procedure(), method.return_type());
      for (const auto& property : properties)
        if (property.has_getter()) add(property.getter().procedure(), property.type());
    };
    add_members(service.procedures(), service.properties());
    for (const auto& cls : service.classes()) {
      add_members(cls.methods(), cls.properties());
      for (const auto& method : cls.static_methods()) add(method.procedure(), method.return_type());
    }
  }
  return result;
}

void Connection::add_arguments(schema::ProcedureCall* call,
                               const std::vector<encoder::Value>& args) {
  for (unsigned int i = 0; i < args.size(); i++) {
    schema::Argument* arg = call->add_arguments();
    arg->set_position(i);
    // A null argument is signaled by is_null with the value left unset.
    if (args[i].is_null)
      arg->set_is_null(true);
    else
      arg->set_value(args[i].value);
  }
}

schema::Request Connection::build_request(std::string_view service, std::string_view procedure,
                                          const std::vector<encoder::Value>& args) {
  schema::Request request;
  schema::ProcedureCall* call = request.add_calls();
  call->set_service(service);
  call->set_procedure(procedure);
  add_arguments(call, args);
  return request;
}

schema::ProcedureCall Connection::build_call(std::string_view service, std::string_view procedure,
                                             const std::vector<encoder::Value>& args) {
  schema::ProcedureCall call;
  call.set_service(service);
  call.set_procedure(procedure);
  add_arguments(&call, args);
  return call;
}

void Connection::add_exception_thrower(const std::string& service, const std::string& name,
                                       const std::function<void(std::string)>& thrower) {
  if (state) state->throwers->add(service, name, thrower);
}

bool Connection::get_function_return_type(uint64_t id, schema::Type* type) const {
  check_connected();
  std::lock_guard<std::mutex> guard(state->function_types_lock);
  auto entry = state->function_return_types.find(id);
  if (entry == state->function_return_types.end()) return false;
  *type = entry->second;
  return true;
}

void Connection::set_function_return_type(uint64_t id, const schema::Type& type) const {
  std::lock_guard<std::mutex> guard(state->function_types_lock);
  state->function_return_types[id] = type;
}

bool Connection::get_function_parameter_types(uint64_t id, std::vector<schema::Type>* types) const {
  check_connected();
  std::lock_guard<std::mutex> guard(state->function_types_lock);
  auto entry = state->function_parameter_types.find(id);
  if (entry == state->function_parameter_types.end()) return false;
  *types = entry->second;
  return true;
}

void Connection::set_function_parameter_types(uint64_t id,
                                              const std::vector<schema::Type>& types) const {
  std::lock_guard<std::mutex> guard(state->function_types_lock);
  state->function_parameter_types[id] = types;
}

void detail::ExceptionThrowers::add(const std::string& service, const std::string& name,
                                    const std::function<void(std::string)>& thrower) {
  std::lock_guard<std::mutex> guard(lock);
  throwers[std::make_pair(service, name)] = thrower;
}

void detail::ExceptionThrowers::throw_exception(const schema::Error& error) const {
  std::string message = error.description();
  if (!error.stack_trace().empty()) message += "\nServer stack trace:\n" + error.stack_trace();
  if (!error.service().empty() && !error.exception().empty()) {
    auto key = std::make_pair(error.service(), error.exception());
    std::unique_lock<std::mutex> guard(lock);
    auto thrower = throwers.find(key);
    if (thrower == throwers.end()) {
      // The type is unknown here if the generated header for its service was never
      // instantiated in this translation unit, so nothing registered a thrower for it.
      // Report the error itself, named by its type on the server.
      throw ServerError(error.service() + "." + error.exception() + ": " + message);
    }
    // Copy the thrower and release the lock before calling it: it throws, and it must not
    // be holding this lock while the exception propagates out through the caller.
    auto fn = thrower->second;
    guard.unlock();
    fn(message);
  } else {
    throw ServerError(message);
  }
}

void Connection::check_connected() const {
  if (!state) throw ConnectionError("Not connected to a server");
}

StreamManager& Connection::streams() const {
  check_connected();
  return *state->stream_manager;
}

std::shared_ptr<StreamImpl> Connection::add_stream(const schema::ProcedureCall& call) {
  check_connected();
  uint64_t id = internal_procedures::add_stream(this, call);
  return streams().get_stream(*this, id);
}

std::shared_ptr<StreamImpl> Connection::get_stream(uint64_t id) {
  return streams().get_stream(*this, id);
}

Condition& Connection::get_stream_update_condition() const {
  return streams().get_update_condition();
}

std::unique_lock<RecursiveMutex>& Connection::get_stream_update_condition_lock() const {
  return streams().get_update_condition_lock();
}

void Connection::acquire_stream_update() { streams().acquire_update(); }

void Connection::release_stream_update() { streams().release_update(); }

void Connection::wait_for_stream_update(double timeout) {
  auto duration = wait_duration(timeout);
  // Set before the close wakes the waiters, so a wait that starts after the wake returns
  if (streams().is_closed()) return;
  if (duration)
    streams().get_update_condition().wait_for(*duration);
  else
    streams().get_update_condition().wait();
}

int Connection::add_stream_update_callback(const Callback& callback) {
  return streams().add_update_callback(callback);
}

void Connection::remove_stream_update_callback(int tag) { streams().remove_update_callback(tag); }

}  // namespace krpc
