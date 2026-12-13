package krpc

import (
	"context"
	"errors"
	"net"
	"testing"
	"time"

	"github.com/krpc/krpc-go/internal/schema"
)

// A connection over a pipe, with its reading goroutine, and a write that blocks, as a pipe
// holds no data until the other end reads it
func blockedConn(t *testing.T) (*Connection, net.Conn) {
	client, server := net.Pipe()
	t.Cleanup(func() { server.Close() })
	c := newConn(client, 0)
	go c.readLoop()
	go c.write(context.Background(), &schema.Message{})
	for len(c.writeLock) == 0 {
		time.Sleep(time.Millisecond)
	}
	return c, server
}

// Fails the test unless the channel closes before the limit, two disconnect waits and more
func closesSoon(t *testing.T, done <-chan struct{}, what string) {
	t.Helper()
	select {
	case <-done:
	case <-time.After(5 * closeWaitLimit):
		t.Fatalf("%s blocked behind a write", what)
	}
}

func TestCloseWithABlockedWrite(t *testing.T) {
	c, _ := blockedConn(t)
	closed := make(chan struct{})
	go func() {
		c.Close()
		close(closed)
	}()
	closesSoon(t, closed, "Close")
}

func TestProtocolFailureWithABlockedWrite(t *testing.T) {
	c, server := blockedConn(t)
	// A size prefix of more than ten bytes is malformed
	go server.Write([]byte{0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff})
	closesSoon(t, c.done, "The failure")
}

func TestCallDeadlineWithABlockedWrite(t *testing.T) {
	c, _ := blockedConn(t)
	ctx, cancel := context.WithTimeout(context.Background(), 10*time.Millisecond)
	defer cancel()
	called := make(chan error, 1)
	go func() {
		_, err := c.invoke(ctx, &schema.ProcedureCall{Service: "KRPC", Procedure: "GetStatus"}, nil)
		called <- err
	}()
	select {
	case err := <-called:
		if err != context.DeadlineExceeded {
			t.Fatalf("the call failed with %v, where the deadline is expected", err)
		}
	case <-time.After(5 * closeWaitLimit):
		t.Fatal("the call blocked behind a write past its deadline")
	}
	c.mu.Lock()
	defer c.mu.Unlock()
	if c.err != nil || len(c.pending) != 0 {
		t.Errorf("the connection failed with %v, or keeps %d pending calls", c.err, len(c.pending))
	}
}

func TestCallAfterClose(t *testing.T) {
	c, _ := blockedConn(t)
	c.Close()
	_, err := c.invoke(context.Background(), &schema.ProcedureCall{Service: "KRPC", Procedure: "GetStatus"}, nil)
	var connErr *ConnectionError
	if !errors.Is(err, ErrClosed) || !errors.As(err, &connErr) || connErr.Unwrap() != nil {
		t.Fatalf("the call failed with %v, where ErrClosed with no cause is expected", err)
	}
	if err := c.Close(); err != nil {
		t.Errorf("a second Close returned %v", err)
	}
}
