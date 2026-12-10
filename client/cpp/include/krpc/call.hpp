#pragma once

#include <string>
#include <utility>

#include "krpc/connection.hpp"
#include "krpc/encoder.hpp"
#include "krpc/krpc.pb.hpp"
#include "krpc/stream.hpp"

namespace krpc {

/**
 * A call of a remote procedure, with its arguments or as a call template. KRPC::Expression::call
 * and KRPC::Expression::call_with_arguments take one.
 */
class Procedure {
 protected:
  explicit Procedure(schema::ProcedureCall call) : call(std::move(call)) {}

  schema::ProcedureCall call;

 private:
  friend std::string encoder::encode(const Procedure& procedure);
};

/**
 * A call of a remote procedure that returns a value of type T, with its arguments. A generated
 * member's _call function returns one.
 */
template <typename T>
class Call : public Procedure {
 public:
  /** A call made through the connection. For generated service code only, outside the client's
      compatibility guarantee. */
  Call(const Connection& connection, schema::ProcedureCall call)
      : Procedure(std::move(call)), connection(connection) {}
  /** Add a stream of the call. */
  Stream<T> stream() const { return Stream<T>(connection, call); }

 private:
  // Mutable as adding a stream registers it with the connection
  mutable Connection connection;
};

/**
 * A call of a remote procedure with no arguments, for KRPC::Expression::call_with_arguments. A
 * generated member's _call_template function returns one.
 */
class CallTemplate : public Procedure {
 public:
  /** A call template. For generated service code only, outside the client's compatibility
      guarantee. */
  explicit CallTemplate(schema::ProcedureCall call) : Procedure(std::move(call)) {}
};

namespace encoder {

inline std::string encode(const Procedure& procedure) { return encode(procedure.call); }

}  // namespace encoder

}  // namespace krpc
