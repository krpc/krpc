// Package krpc is the Go client for kRPC, a Remote Procedure Call server for Kerbal Space
// Program. It connects to the server over TCP/IP or a local socket, and calls the server's
// procedures through the generated packages of its services:
//
//	conn, err := krpc.Connect(ctx, krpc.Options{Name: "Example"})
//	if err != nil {
//		return err
//	}
//	defer conn.Close()
//	status, err := krpc.New(conn).GetStatus(ctx)
//
// Every call takes a context, which bounds the wait for the response. A connection is safe
// for concurrent use.
//
// The guide to the client is at https://krpc.github.io/krpc/latest/go.html.
package krpc
