#include <krpc_cnano/communication.h>

#include "gtest/gtest.h"

// The socket transports read and write through the same calls, so these cover both of them. They
// run over a socket pair, which behaves as a connected socket does without needing a server to
// connect to. The serial transport reads and writes any file descriptor, so the tests of
// interrupted calls cover it too. Winsock has no equivalent, so these are POSIX only.
#if defined(KRPC_PLATFORM_POSIX)

#include <pthread.h>
#include <signal.h>
#include <sys/socket.h>
#include <sys/time.h>
#include <unistd.h>

#include <chrono>
#include <cstring>
#include <functional>
#include <thread>
#include <vector>

namespace {

volatile sig_atomic_t alarms = 0;

void count_alarm(int) { alarms++; }

krpc_connection_t socket_connection(int fd) {
  krpc_connection_t connection;
  connection.transport = &krpc_transport_socket;
  connection.handle = static_cast<uintptr_t>(fd);
  return connection;
}

}  // namespace

// Writing to a socket whose peer has gone must report the failure. Left to itself it raises
// SIGPIPE, whose default action ends the program before the caller is told anything, so
// this test crashes when the signal is not suppressed.
TEST(test_socket, test_write_peer_closed) {
  int fds[2];
  ASSERT_EQ(0, socketpair(AF_UNIX, SOCK_STREAM, 0, fds));
  ASSERT_EQ(0, close(fds[1]));

  const uint8_t data[] = {1, 2, 3, 4};
  krpc_error_t error = krpc_write(socket_connection(fds[0]), data, sizeof(data));
  close(fds[0]);

  ASSERT_EQ(KRPC_ERROR_IO, error);
}

// The transports whose calls a signal can interrupt
class test_interrupted : public ::testing::TestWithParam<const krpc_transport_t*> {
 protected:
  void SetUp() override { ASSERT_EQ(0, socketpair(AF_UNIX, SOCK_STREAM, 0, fds)); }

  void TearDown() override {
    close(fds[0]);
    close(fds[1]);
  }

  // Run a call that blocks until the peer acts, with a signal that interrupts it first
  krpc_error_t interrupt(const std::function<krpc_error_t(krpc_connection_t)>& call,
                         const std::function<void()>& peer) {
    // A handler with no SA_RESTART, so an interrupted call is resumed by the program and not
    // by the system
    struct sigaction action;
    struct sigaction previous_action;
    std::memset(&action, 0, sizeof(action));
    action.sa_handler = &count_alarm;
    sigemptyset(&action.sa_mask);
    action.sa_flags = 0;
    alarms = 0;
    EXPECT_EQ(0, sigaction(SIGALRM, &action, &previous_action));

    // The signal goes to a thread that is not blocking it, so it is blocked here for as long as
    // it takes to start the peer, leaving this thread, the one that blocks in the call, to take it
    sigset_t alarm_signal;
    sigset_t previous_mask;
    sigemptyset(&alarm_signal);
    sigaddset(&alarm_signal, SIGALRM);
    EXPECT_EQ(0, pthread_sigmask(SIG_BLOCK, &alarm_signal, &previous_mask));
    std::thread thread([&peer]() {
      std::this_thread::sleep_for(std::chrono::milliseconds(200));
      peer();
    });
    EXPECT_EQ(0, pthread_sigmask(SIG_SETMASK, &previous_mask, nullptr));

    // Well before the peer acts, so that the call is interrupted while blocked
    struct itimerval timer;
    std::memset(&timer, 0, sizeof(timer));
    timer.it_value.tv_usec = 50000;
    EXPECT_EQ(0, setitimer(ITIMER_REAL, &timer, nullptr));

    krpc_connection_t connection = {GetParam(), static_cast<uintptr_t>(fds[0])};
    krpc_error_t error = call(connection);
    // A write that failed leaves the peer waiting for the rest of its data
    if (error != KRPC_OK) shutdown(fds[0], SHUT_WR);
    thread.join();
    sigaction(SIGALRM, &previous_action, nullptr);
    EXPECT_GT(alarms, 0);
    return error;
  }

  int fds[2];
};

// A signal delivered while a read is blocked interrupts it, and the read has to carry on from
// where it stopped: reporting a failure would leave the rest of the message on the connection for
// the next call to read as its own.
TEST_P(test_interrupted, test_read) {
  const uint8_t data[] = {1, 2, 3, 4, 5, 6, 7, 8};
  ASSERT_EQ(3, send(fds[1], data, 3, 0));
  uint8_t buf[8] = {0};
  auto call = [&buf](krpc_connection_t connection) {
    return krpc_read(connection, buf, sizeof(buf));
  };
  auto peer = [this, &data]() { EXPECT_EQ(5, send(fds[1], data + 3, 5, 0)); };
  ASSERT_EQ(KRPC_OK, interrupt(call, peer));
  for (size_t i = 0; i < sizeof(buf); i++) ASSERT_EQ(data[i], buf[i]);
}

// A write larger than the socket's buffers blocks part way through. A signal then ends it with
// the count written so far, and the write has to send the rest.
TEST_P(test_interrupted, test_write) {
  std::vector<uint8_t> data(4 << 20);
  for (size_t i = 0; i < data.size(); i++) data[i] = static_cast<uint8_t>(i % 251);
  std::vector<uint8_t> received(data.size());
  auto call = [&data](krpc_connection_t connection) {
    return krpc_write(connection, data.data(), data.size());
  };
  auto peer = [this, &received]() {
    auto size = static_cast<ssize_t>(received.size());
    EXPECT_EQ(size, recv(fds[1], received.data(), received.size(), MSG_WAITALL));
  };
  ASSERT_EQ(KRPC_OK, interrupt(call, peer));
  ASSERT_TRUE(data == received);
}

INSTANTIATE_TEST_SUITE_P(test_socket, test_interrupted,
                         ::testing::Values(&krpc_transport_socket, &krpc_transport_serial),
                         [](const ::testing::TestParamInfo<const krpc_transport_t*>& transport) {
                           return transport.param == &krpc_transport_serial ? "serial" : "socket";
                         });

// Each opener fails on an endpoint with no server, and leaves the connection with no transport
TEST(test_socket, test_open_no_server) {
  krpc_connection_t connection = {&krpc_transport_socket, 1};
  ASSERT_EQ(KRPC_ERROR_CONNECTION, krpc_open_tcp(&connection, "127.0.0.1", 1));
  ASSERT_EQ(nullptr, connection.transport);
  connection.transport = &krpc_transport_socket;
  ASSERT_EQ(KRPC_ERROR_CONNECTION,
            krpc_open_localsocket(&connection, "/nonexistent/krpc-cnano-test.sock"));
  ASSERT_EQ(nullptr, connection.transport);
  connection.transport = &krpc_transport_socket;
  ASSERT_EQ(KRPC_ERROR_CONNECTION,
            krpc_open_serial(&connection, "/nonexistent/krpc-cnano-test-port"));
  ASSERT_EQ(nullptr, connection.transport);
}

#endif
