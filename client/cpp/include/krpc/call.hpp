#pragma once

#include <utility>

#include "krpc/connection.hpp"
#include "krpc/krpc.pb.hpp"
#include "krpc/stream.hpp"

namespace krpc {

/**
 * A call of a remote procedure that returns a value of type T, with its arguments. A generated
 * member's _call function returns one. It converts to the schema::ProcedureCall it holds, so it
 * can be passed where one is expected, such as to KRPC::Expression::call.
 */
template <typename T>
class Call {
 public:
  Call(const Connection& connection, schema::ProcedureCall call)
      : connection(connection), call(std::move(call)) {}
  /** Add a stream of the call. */
  Stream<T> stream() const { return Stream<T>(connection, call); }
  /** The call, as a message for the server. */
  operator const schema::ProcedureCall&() const& { return call; }
  /** The call, as a message for the server, moved out of a temporary. */
  operator schema::ProcedureCall() && { return std::move(call); }

 private:
  // Mutable as adding a stream registers it with the connection
  mutable Connection connection;
  schema::ProcedureCall call;
};

}  // namespace krpc
