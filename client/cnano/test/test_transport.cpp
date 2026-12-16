#include <krpc_cnano.h>

#include <cstring>
#include <iterator>
#include <vector>

#include "gtest/gtest.h"
#include "memory_link.h"

namespace {

// A Message holding a connection response with status OK and protocol version 3, framed with
// its size
const uint8_t connection_response_ok[] = {0x06, 0x2a, 0x04, 0x08, 0x00, 0x20, 0x03};

// The same with status DENIED
const uint8_t connection_response_denied[] = {0x06, 0x2a, 0x04, 0x08, 0x05, 0x20, 0x03};

}  // namespace

TEST(test_transport, test_read_write_close) {
  memory_link link;
  link.incoming = {1, 2, 3};
  krpc_connection_t connection = memory_connection(&link);

  uint8_t buf[3] = {0};
  ASSERT_EQ(KRPC_OK, krpc_read(connection, buf, sizeof(buf)));
  ASSERT_EQ(std::vector<uint8_t>({1, 2, 3}), std::vector<uint8_t>(buf, buf + sizeof(buf)));
  ASSERT_EQ(KRPC_ERROR_EOF, krpc_read(connection, buf, 1));

  ASSERT_EQ(KRPC_OK, krpc_write(connection, buf, sizeof(buf)));
  ASSERT_EQ(std::vector<uint8_t>({1, 2, 3}), link.outgoing);

  ASSERT_EQ(KRPC_OK, krpc_close(connection));
  ASSERT_EQ(1, link.closes);
}

// A transport with no close function has nothing to close
TEST(test_transport, test_close_without_close_function) {
  const krpc_transport_t transport = {&memory_read, &memory_write, nullptr, false};
  memory_link link;
  ASSERT_EQ(KRPC_OK, krpc_close(memory_connection(&link, &transport)));
}

// The client talks to a server through a transport the program supplies
TEST(test_transport, test_connect) {
  memory_link link;
  link.incoming.assign(std::begin(connection_response_ok), std::end(connection_response_ok));
  krpc_connection_t connection = memory_connection(&link);

  ASSERT_EQ(KRPC_OK, krpc_connect(connection, "test"));
  ASSERT_FALSE(link.outgoing.empty());
  ASSERT_EQ(KRPC_OK, krpc_disconnect(connection));
  ASSERT_EQ(1, link.closes);
}

// A connection whose open failed has no transport, and every call on it fails
TEST(test_transport, test_not_open) {
  krpc_connection_t connection = {nullptr, 0};
  uint8_t buf[1] = {0};
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_connect(connection, "test"));
  ASSERT_EQ(KRPC_ERROR_IO, krpc_read(connection, buf, sizeof(buf)));
  ASSERT_EQ(KRPC_ERROR_IO, krpc_write(connection, buf, sizeof(buf)));
  ASSERT_EQ(KRPC_ERROR_IO, krpc_close(connection));
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_disconnect(connection));
}

// A failed connect closes a connection that is not resumable, and leaves a resumable one open
// for the program to retry
TEST(test_transport, test_connect_failed) {
  const krpc_transport_t resumable = {&memory_read, &memory_write, &memory_close, true};

  memory_link closed;
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_connect(memory_connection(&closed), "test"));
  ASSERT_EQ(1, closed.closes);

  memory_link kept;
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_connect(memory_connection(&kept, &resumable), "test"));
  ASSERT_EQ(0, kept.closes);

  // A refusal closes a resumable connection too, as a retry gets the same answer
  memory_link refused;
  refused.incoming.assign(std::begin(connection_response_denied),
                          std::end(connection_response_denied));
  ASSERT_EQ(KRPC_ERROR_CONNECTION_REFUSED,
            krpc_connect(memory_connection(&refused, &resumable), "test"));
  ASSERT_EQ(1, refused.closes);
}

// A disconnect after a failed connect, or after another disconnect, does not close the
// connection again
TEST(test_transport, test_disconnect_once_closed) {
  memory_link failed;
  krpc_connection_t connection = memory_connection(&failed);
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_connect(connection, "test"));
  ASSERT_EQ(KRPC_OK, krpc_disconnect(connection));
  ASSERT_EQ(1, failed.closes);

  memory_link link;
  link.incoming.assign(std::begin(connection_response_ok), std::end(connection_response_ok));
  connection = memory_connection(&link);
  ASSERT_EQ(KRPC_OK, krpc_connect(connection, "test"));
  ASSERT_EQ(KRPC_OK, krpc_disconnect(connection));
  ASSERT_EQ(KRPC_OK, krpc_disconnect(connection));
  ASSERT_EQ(1, link.closes);
}

// A null name connects with no name
TEST(test_transport, test_connect_without_a_name) {
  memory_link link;
  link.incoming.assign(std::begin(connection_response_ok), std::end(connection_response_ok));
  krpc_connection_t connection = memory_connection(&link);
  ASSERT_EQ(KRPC_OK, krpc_connect(connection, nullptr));
  ASSERT_EQ(KRPC_OK, krpc_disconnect(connection));
}
