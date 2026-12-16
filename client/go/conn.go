package krpc

import (
	"bytes"
	"context"
	"errors"
	"fmt"
	"io"
	"net"
	"sync"
	"time"

	"github.com/krpc/krpc-go/internal/faults"
	"github.com/krpc/krpc-go/internal/schema"
	"google.golang.org/protobuf/encoding/protowire"
	"google.golang.org/protobuf/proto"
)

// The protocol version the client speaks
const protocolVersion = 3

// The timeouts a zero Options field takes
const (
	defaultHandshakeTimeout = 5 * time.Second
	defaultStallTimeout     = 30 * time.Second
)

// The time Close waits for the server to close its side, and the time a disconnect waits for
// the write lock
const closeWaitLimit = time.Second

// The size limit of a message, as the size prefix is a 32-bit value
const maxMessageSize = 1<<32 - 1

// The most bytes a size prefix takes
const maxPrefixLength = 5

// Opens the socket of a connection. The in-game tests of the documentation examples replace it,
// in a build with the krpc_test_redirect tag.
var dial = func(ctx context.Context, network, address string) (net.Conn, error) {
	var dialer net.Dialer
	return dialer.DialContext(ctx, network, address)
}

// Options are the settings of a connection.
type Options struct {
	// The name the server shows for the client.
	Name string
	// The server's address as host:port, for Connect. Defaults to "127.0.0.1:50000".
	Address string
	// The path of the server's socket, for ConnectLocal. Defaults to the default path:
	// krpc.sock in XDG_RUNTIME_DIR, or krpc-<user>.sock in /tmp.
	Path string
	// The time the server has to answer the connection request. Zero is 5 seconds, and a
	// negative value is no limit. The context passed to Connect also bounds it.
	HandshakeTimeout time.Duration
	// The time a message can go without receiving a byte, once its first byte has arrived.
	// Zero is 30 seconds, and a negative value is no limit.
	StallTimeout time.Duration
}

// Connection is a connection to the server. It is safe for concurrent use.
type Connection struct {
	conn         net.Conn
	stallTimeout time.Duration
	// The client's identifier, from the connection response
	clientID []byte

	// The write lock, held for one whole message. A channel, so that a disconnect can give up
	// waiting for it.
	writeLock chan struct{}
	mu        sync.Mutex
	nextID    uint64
	// The calls waiting for their responses, by request id, and the requests whose callers
	// stopped waiting, with whether each adds a stream
	pending   map[uint64]*pendingCall
	abandoned map[uint64]bool
	// The streams the client holds, by id
	streams map[uint64]*streamState
	// The types of the server side functions the client has used, by object id
	functions map[uint64]*functionTypes
	// The error that ended the connection, once it has ended
	err    error
	closed bool
	// Closed once the read loop returns
	done chan struct{}
}

type result struct {
	response *schema.Response
	err      error
}

// A call waiting for its response. For a call that adds a stream, the hook runs on the reading
// goroutine with the stream's id as the response arrives, before the next message is read.
type pendingCall struct {
	ch         chan result
	addsStream func(id uint64)
}

// Connect connects to the server over TCP/IP. The context bounds the dial and the handshake.
func Connect(ctx context.Context, opts Options) (*Connection, error) {
	address := opts.Address
	if address == "" {
		address = "127.0.0.1:50000"
	}
	return connect(ctx, "tcp", address, opts)
}

// ConnectLocal connects to the server over a local socket. The context bounds the dial and
// the handshake.
func ConnectLocal(ctx context.Context, opts Options) (*Connection, error) {
	path := opts.Path
	if path == "" {
		var err error
		if path, err = DefaultSocketPath(); err != nil {
			return nil, err
		}
	}
	if err := checkSocketPath(path); err != nil {
		return nil, err
	}
	return connect(ctx, "unix", path, opts)
}

func timeout(value, fallback time.Duration) time.Duration {
	if value == 0 {
		return fallback
	}
	return value
}

func connect(ctx context.Context, network, address string, opts Options) (*Connection, error) {
	handshakeTimeout := timeout(opts.HandshakeTimeout, defaultHandshakeTimeout)
	if handshakeTimeout > 0 {
		var cancel context.CancelFunc
		ctx, cancel = context.WithTimeout(ctx, handshakeTimeout)
		defer cancel()
	}
	netConn, err := dial(ctx, network, address)
	if err != nil {
		return nil, &ConnectionError{Message: "failed to connect to " + address, Err: err}
	}
	c := newConn(netConn, timeout(opts.StallTimeout, defaultStallTimeout))
	if err := c.handshake(ctx, opts.Name); err != nil {
		netConn.Close()
		return nil, err
	}
	go c.readLoop()
	return c, nil
}

func newConn(netConn net.Conn, stallTimeout time.Duration) *Connection {
	return &Connection{
		conn:         netConn,
		stallTimeout: stallTimeout,
		pending:      map[uint64]*pendingCall{},
		abandoned:    map[uint64]bool{},
		streams:      map[uint64]*streamState{},
		functions:    map[uint64]*functionTypes{},
		done:         make(chan struct{}),
		writeLock:    make(chan struct{}, 1),
	}
}

// Sends the connection request and reads the response. The context's deadline, or its
// cancellation, interrupts the read.
func (c *Connection) handshake(ctx context.Context, name string) error {
	fired := make(chan struct{})
	stop := context.AfterFunc(ctx, func() {
		c.conn.SetDeadline(time.Unix(1, 0))
		close(fired)
	})
	defer stop()
	request := &schema.Message{Content: &schema.Message_ConnectionRequest{
		ConnectionRequest: &schema.ConnectionRequest{
			ClientName:      name,
			ProtocolVersion: protocolVersion,
		},
	}}
	if err := c.write(ctx, request); err != nil {
		return &ConnectionError{Message: "failed to send the connection request", Err: err}
	}
	// The handshake timeout covers the whole response, so no stall timeout applies
	message, err := readMessage(c.conn, 0)
	if err != nil {
		if ctx.Err() != nil {
			err = ctx.Err()
			if errors.Is(err, context.DeadlineExceeded) {
				return &ConnectionError{Message: "timed out waiting for the connection response", Err: err}
			}
		}
		return &ConnectionError{Message: "failed to receive the connection response", Err: err}
	}
	// Once the context has set the deadline, the connection is of no further use
	if !stop() {
		<-fired
		return &ConnectionError{Message: "timed out waiting for the connection response", Err: ctx.Err()}
	}
	switch content := message.Content.(type) {
	case *schema.Message_ConnectionResponse:
		response := content.ConnectionResponse
		if response.Status != schema.ConnectionResponse_OK {
			return &ConnectionError{
				Message: "the server refused the connection: " + response.Message,
				Status:  ConnectionStatus(response.Status.String()),
			}
		}
		if response.ProtocolVersion != protocolVersion {
			return &ConnectionError{Message: fmt.Sprintf(
				"the server accepted protocol version %d, where %d was requested",
				response.ProtocolVersion, protocolVersion)}
		}
		c.clientID = response.ClientIdentifier
		return nil
	case *schema.Message_Disconnect:
		return disconnectError(content.Disconnect)
	}
	return &ConnectionError{Message: "the server sent a message other than the connection response"}
}

func disconnectError(d *schema.Disconnect) error {
	// An undeclared value is its number
	reason := d.Reason.String()
	message := "the server ended the connection (" + reason + ")"
	if d.Message != "" {
		message += ": " + d.Message
	}
	return &ConnectionError{Message: message, Reason: DisconnectReason(reason)}
}

// A message with its size prefix
func frame(message *schema.Message) ([]byte, error) {
	size := proto.Size(message)
	data := protowire.AppendVarint(make([]byte, 0, protowire.SizeVarint(uint64(size))+size), uint64(size))
	return proto.MarshalOptions{UseCachedSize: true}.MarshalAppend(data, message)
}

// Writes a message with its size prefix, unless the context ends while another write holds
// the write lock
func (c *Connection) write(ctx context.Context, message *schema.Message) error {
	data, err := frame(message)
	if err != nil {
		return err
	}
	select {
	case c.writeLock <- struct{}{}:
	case <-ctx.Done():
		return ctx.Err()
	}
	defer func() { <-c.writeLock }()
	if err := faults.TakeWriteFault(); err != nil {
		return err
	}
	_, err = c.conn.Write(data)
	return err
}

// Writes a disconnect, unless another write holds the write lock past the limit, as one
// blocked on a full send buffer does. Returns whether it wrote the disconnect.
func (c *Connection) writeDisconnect(disconnect *schema.Disconnect) bool {
	ctx, cancel := context.WithTimeout(context.Background(), closeWaitLimit)
	defer cancel()
	return c.write(ctx, &schema.Message{Content: &schema.Message_Disconnect{Disconnect: disconnect}}) == nil
}

// A protocol failure, which the client answers with a disconnect giving the reason
type protocolFailure struct {
	reason  schema.Disconnect_Reason
	message string
}

func (e *protocolFailure) Error() string { return e.message }

// Reads one message. Once its first byte arrives, the rest must arrive within the stall
// timeout, when it is positive.
func readMessage(conn net.Conn, stallTimeout time.Duration) (*schema.Message, error) {
	r := &stallReader{conn: conn, stallTimeout: stallTimeout}
	size, err := readSize(r)
	if err != nil {
		return nil, err
	}
	// The buffer grows as the message arrives, so a corrupt size allocates no more than the
	// bytes the connection gives
	var data bytes.Buffer
	if _, err := io.CopyN(&data, r, int64(size)); err != nil {
		if err == io.EOF {
			err = io.ErrUnexpectedEOF
		}
		return nil, err
	}
	if r.started && r.stallTimeout > 0 {
		conn.SetReadDeadline(time.Time{})
	}
	message := &schema.Message{}
	if err := proto.Unmarshal(data.Bytes(), message); err != nil {
		return nil, &protocolFailure{schema.Disconnect_MALFORMED_MESSAGE, "malformed message: " + err.Error()}
	}
	return message, nil
}

// Reads the size prefix of a message, a varint of a 32-bit value
func readSize(r io.ByteReader) (uint64, error) {
	var size uint64
	for i := 0; i < maxPrefixLength; i++ {
		b, err := r.ReadByte()
		if err != nil {
			return 0, err
		}
		size |= uint64(b&0x7f) << (7 * i)
		if b&0x80 == 0 {
			if size > maxMessageSize {
				return 0, &protocolFailure{schema.Disconnect_MALFORMED_MESSAGE, "message size over 32 bits"}
			}
			return size, nil
		}
	}
	return 0, &protocolFailure{schema.Disconnect_MALFORMED_MESSAGE, "malformed message size"}
}

// Reads the bytes of one message, with the stall timeout from its first byte
type stallReader struct {
	conn         net.Conn
	stallTimeout time.Duration
	started      bool
}

var errStall = &protocolFailure{schema.Disconnect_TIMEOUT, "a message stalled partway"}

func (r *stallReader) Read(p []byte) (int, error) {
	if r.started && r.stallTimeout > 0 {
		r.conn.SetReadDeadline(time.Now().Add(r.stallTimeout))
	}
	n, err := r.conn.Read(p)
	if n > 0 {
		r.started = true
	}
	if err != nil {
		var netErr net.Error
		if r.started && r.stallTimeout > 0 && errors.As(err, &netErr) && netErr.Timeout() {
			err = errStall
		} else if r.started && err == io.EOF {
			err = io.ErrUnexpectedEOF
		}
	}
	return n, err
}

func (r *stallReader) ReadByte() (byte, error) {
	var b [1]byte
	_, err := io.ReadFull(r, b[:])
	return b[0], err
}

// Reads messages until the connection ends, passing each response to its call
func (c *Connection) readLoop() {
	defer close(c.done)
	for {
		message, err := readMessage(c.conn, c.stallTimeout)
		if err != nil {
			c.fail(err)
			return
		}
		switch content := message.Content.(type) {
		case *schema.Message_Response:
			if err := c.deliver(content.Response); err != nil {
				c.fail(err)
				return
			}
		case *schema.Message_StreamUpdate:
			c.update(content.StreamUpdate)
		case *schema.Message_Disconnect:
			c.fail(disconnectError(content.Disconnect))
			return
		case nil:
			// A message the client does not know
		default:
			c.fail(&protocolFailure{schema.Disconnect_PROTOCOL_ERROR, "a message from the server in the wrong direction"})
			return
		}
	}
}

// Passes a response to the call waiting for it
func (c *Connection) deliver(response *schema.Response) error {
	c.mu.Lock()
	if call, ok := c.pending[response.Id]; ok {
		delete(c.pending, response.Id)
		c.mu.Unlock()
		if call.addsStream != nil {
			if id, ok := streamID(response); ok {
				call.addsStream(id)
			}
		}
		call.ch <- result{response: response}
		return nil
	}
	defer c.mu.Unlock()
	if addsStream, ok := c.abandoned[response.Id]; ok {
		delete(c.abandoned, response.Id)
		// No handle holds the stream. The remove runs on its own goroutine, as the reading
		// goroutine makes no writes.
		if addsStream {
			if id, ok := streamID(response); ok {
				go c.removeStream(context.Background(), id)
			}
		}
		return nil
	}
	// A response that arrives once the client has sent its disconnect reaches no call
	if c.closed {
		return nil
	}
	return &protocolFailure{schema.Disconnect_PROTOCOL_ERROR,
		fmt.Sprintf("a response with id %d, which matches no request", response.Id)}
}

// Ends the connection with an error, failing the calls waiting for responses. A protocol
// failure sends a disconnect with its reason first. The reading goroutine reads no further
// message, so its wait for the write lock blocks no other read.
func (c *Connection) fail(err error) {
	var connErr *ConnectionError
	var failure *protocolFailure
	switch {
	case errors.As(err, &connErr):
		// The error the connection ended with already, which Close passes
	case errors.As(err, &failure):
		if c.writeDisconnect(&schema.Disconnect{Reason: failure.reason, Message: failure.message}) {
			c.drain()
		}
		err = &ConnectionError{Message: "the connection failed", Err: failure}
	default:
		err = &ConnectionError{Message: "the connection ended", Err: err}
	}
	c.mu.Lock()
	if c.err == nil {
		c.err = err
	}
	c.failPending(err, false)
	c.conn.Close()
}

// Closes the write side of the connection, which sends the server an end of stream
func (c *Connection) closeWrite() {
	if hc, ok := c.conn.(interface{ CloseWrite() error }); ok {
		hc.CloseWrite()
	}
}

// Closes the write side, then discards what the server sends until it closes, for up to the
// close wait limit. Called on the reading goroutine. A socket closed with unread bytes resets
// the connection, and on Windows the reset discards the disconnect before the server reads it.
func (c *Connection) drain() {
	c.closeWrite()
	c.conn.SetReadDeadline(time.Now().Add(closeWaitLimit))
	io.Copy(io.Discard, c.conn)
}

// Fails the calls waiting for responses, and ends each stream, discarding an unseen firing for
// a close, with c.mu held, which it releases
func (c *Connection) failPending(err error, discard bool) {
	pending := c.pending
	c.pending = map[uint64]*pendingCall{}
	streams := c.streams
	c.streams = map[uint64]*streamState{}
	c.mu.Unlock()
	for _, call := range pending {
		call.ch <- result{err: err}
	}
	for _, stream := range streams {
		stream.end(err, discard)
	}
}

// Close ends the connection. It sends a disconnect, and waits up to a second for the server
// to close. It skips the disconnect when another write has held the connection for a second.
// Close of a closed connection returns nil at once.
func (c *Connection) Close() error {
	c.mu.Lock()
	if c.closed {
		c.mu.Unlock()
		return nil
	}
	c.closed = true
	ended := c.err != nil
	if !ended {
		c.err = &ConnectionError{Message: "the connection is closed", closed: true}
	}
	// The calls waiting for responses fail now, as the server may answer them before it
	// reads the disconnect
	c.failPending(c.err, true)
	if !ended && c.writeDisconnect(&schema.Disconnect{Reason: schema.Disconnect_CLOSED}) {
		c.closeWrite()
		select {
		case <-c.done:
		case <-time.After(closeWaitLimit):
		}
	}
	c.fail(c.err)
	<-c.done
	return nil
}

// ClientID is the client's identifier, which KRPC.GetClientID also returns.
func (c *Connection) ClientID() []byte {
	return append([]byte{}, c.clientID...)
}

// The id of the stream a response to a call that adds a stream gives, when it gives one
func streamID(response *schema.Response) (uint64, bool) {
	r, err := result{response: response}.procedureResult()
	if err != nil {
		return 0, false
	}
	id, err := decodeResult(nil, Uint64, r)
	return id, err == nil
}

// Removes a stream on the server
func (c *Connection) removeStream(ctx context.Context, id uint64) error {
	return InvokeVoid(ctx, c, "KRPC", "RemoveStream", Arg(0, Uint64, id))
}

// The error of a call over the connection of a null object
func errNoConnection() error {
	return usageError("a call needs a connection, which a null object has none of")
}

// Sends a request with one call, and waits for its response. addsStream, when not nil, runs on
// the reading goroutine with the id of the stream the call adds.
func (c *Connection) invoke(ctx context.Context, call *schema.ProcedureCall, addsStream func(id uint64)) (*schema.ProcedureResult, error) {
	if c == nil {
		return nil, errNoConnection()
	}
	ch := make(chan result, 1)
	c.mu.Lock()
	if c.err != nil {
		err := c.err
		c.mu.Unlock()
		return nil, err
	}
	c.nextID++
	id := c.nextID
	c.pending[id] = &pendingCall{ch: ch, addsStream: addsStream}
	c.mu.Unlock()

	request := &schema.Message{Content: &schema.Message_Request{
		Request: &schema.Request{Id: id, Calls: []*schema.ProcedureCall{call}},
	}}
	if err := c.write(ctx, request); err != nil {
		// A request the context ended before it was sent leaves the connection usable
		if ctxErr := ctx.Err(); ctxErr != nil && err == ctxErr {
			c.mu.Lock()
			delete(c.pending, id)
			c.mu.Unlock()
			return nil, err
		}
		err = &ConnectionError{Message: "failed to send a request", Err: err}
		c.fail(err)
		return nil, err
	}
	select {
	case r := <-ch:
		return r.procedureResult()
	case <-ctx.Done():
		c.mu.Lock()
		call, waiting := c.pending[id]
		if waiting {
			delete(c.pending, id)
			c.abandoned[id] = call.addsStream != nil
		}
		c.mu.Unlock()
		if waiting {
			return nil, ctx.Err()
		}
		// The response, or the connection's failure, has reached the call already, and any
		// stream it adds is registered
		return (<-ch).procedureResult()
	}
}

// The result of the one call of a request
func (r result) procedureResult() (*schema.ProcedureResult, error) {
	if r.err != nil {
		return nil, r.err
	}
	if r.response.Error != nil {
		return nil, serverError(r.response.Error)
	}
	if len(r.response.Results) != 1 {
		return nil, encodingError("a response holds %d results, where 1 is expected", len(r.response.Results))
	}
	return r.response.Results[0], nil
}
