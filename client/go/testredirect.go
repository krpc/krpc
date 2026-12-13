//go:build krpc_test_redirect

package krpc

import (
	"context"
	"net"
	"os"
)

// Moves the documentation examples' connections to the game a test runs against, when several
// games run the tests at once. doc/test/redirect_connect.c does the same through LD_PRELOAD for
// the clients that connect through libc, which Go does not.
//
//   - A TCP/IP connection to 127.0.0.1 on the TCP/IP, WebSockets or HTTP port (50000, 50001 or
//     50003), as IPv4, as an IPv4-mapped IPv6 address or as localhost, goes to the address in
//     KRPC_TEST_ADDRESS, on the same port.
//   - A local socket connection to the path in KRPC_TEST_LOCALSOCKET_FROM goes to the path in
//     KRPC_TEST_LOCALSOCKET_TO.
func init() {
	next := dial
	dial = func(ctx context.Context, network, address string) (net.Conn, error) {
		return next(ctx, network, redirect(network, address))
	}
}

func redirect(network, address string) string {
	switch network {
	case "tcp":
		to := os.Getenv("KRPC_TEST_ADDRESS")
		host, port, err := net.SplitHostPort(address)
		local := host == "localhost" || net.ParseIP(host).Equal(net.IPv4(127, 0, 0, 1))
		if to != "" && err == nil && local && (port == "50000" || port == "50001" || port == "50003") {
			return net.JoinHostPort(to, port)
		}
	case "unix":
		to := os.Getenv("KRPC_TEST_LOCALSOCKET_TO")
		if to != "" && address == os.Getenv("KRPC_TEST_LOCALSOCKET_FROM") {
			return to
		}
	}
	return address
}
