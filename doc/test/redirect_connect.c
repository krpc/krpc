/* Moves the examples' connections to the game a test runs against, when several games run the
   tests at once. The examples connect to the server's default address and local socket. Each
   game but the first has its server at another loopback address and socket path, so the tests
   load this library into each example with LD_PRELOAD. It wraps connect:

   - A TCP/IP connection to 127.0.0.1 on the TCP/IP, WebSockets or HTTP port (50000, 50001 or
     50003), as IPv4 or as an IPv4-mapped IPv6 address, goes to the address in
     KRPC_TEST_ADDRESS, on the same port.
   - A local socket connection to the path in KRPC_TEST_LOCALSOCKET_FROM goes to the path in
     KRPC_TEST_LOCALSOCKET_TO. */

#define _GNU_SOURCE
#include <arpa/inet.h>
#include <dlfcn.h>
#include <netinet/in.h>
#include <stddef.h>
#include <stdlib.h>
#include <string.h>
#include <sys/socket.h>
#include <sys/un.h>

typedef int (*connect_function)(int, const struct sockaddr *, socklen_t);

static int is_server_port(in_port_t port) {
  return ntohs(port) == 50000 || ntohs(port) == 50001 || ntohs(port) == 50003;
}

int connect(int fd, const struct sockaddr *address, socklen_t length) {
  connect_function next = (connect_function)dlsym(RTLD_NEXT, "connect");
  if (address == NULL)
    return next(fd, address, length);
  const char *to_address = getenv("KRPC_TEST_ADDRESS");
  if (to_address != NULL && address->sa_family == AF_INET &&
      length >= sizeof(struct sockaddr_in)) {
    struct sockaddr_in in;
    memcpy(&in, address, sizeof in);
    if (in.sin_addr.s_addr == htonl(INADDR_LOOPBACK) &&
        is_server_port(in.sin_port) &&
        inet_pton(AF_INET, to_address, &in.sin_addr) == 1)
      return next(fd, (const struct sockaddr *)&in, sizeof in);
  }
  if (to_address != NULL && address->sa_family == AF_INET6 &&
      length >= sizeof(struct sockaddr_in6)) {
    struct sockaddr_in6 in6;
    memcpy(&in6, address, sizeof in6);
    /* The last four bytes of an IPv4-mapped address are the IPv4 address */
    struct in_addr mapped;
    memcpy(&mapped, &in6.sin6_addr.s6_addr[12], sizeof mapped);
    if (IN6_IS_ADDR_V4MAPPED(&in6.sin6_addr) &&
        mapped.s_addr == htonl(INADDR_LOOPBACK) &&
        is_server_port(in6.sin6_port) &&
        inet_pton(AF_INET, to_address, &mapped) == 1) {
      memcpy(&in6.sin6_addr.s6_addr[12], &mapped, sizeof mapped);
      return next(fd, (const struct sockaddr *)&in6, sizeof in6);
    }
  }
  const char *from_path = getenv("KRPC_TEST_LOCALSOCKET_FROM");
  const char *to_path = getenv("KRPC_TEST_LOCALSOCKET_TO");
  if (from_path != NULL && to_path != NULL && address->sa_family == AF_UNIX &&
      length > offsetof(struct sockaddr_un, sun_path)) {
    struct sockaddr_un un;
    memset(&un, 0, sizeof un);
    memcpy(&un, address,
           length < sizeof un ? (size_t)length : sizeof un);
    if (strncmp(un.sun_path, from_path, sizeof un.sun_path) == 0 &&
        strlen(to_path) < sizeof un.sun_path) {
      strcpy(un.sun_path, to_path);
      return next(fd, (const struct sockaddr *)&un,
                  (socklen_t)(offsetof(struct sockaddr_un, sun_path) +
                              strlen(to_path) + 1));
    }
  }
  return next(fd, address, length);
}
