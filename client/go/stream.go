package krpc

import (
	"context"
	"sync"

	"github.com/krpc/krpc-go/internal/schema"
)

// StreamError is a stream or event that was removed, or that cannot be added.
type StreamError struct {
	Message string
}

func (e *StreamError) Error() string {
	return "krpc: " + e.Message
}

func (e *StreamError) remoteError() {}

// Call is a call of a procedure, built without making it, for a stream or a server side
// function. The generated packages build one with the Call form of each member, such as
// flight.MeanAltitudeCall().
type Call[T any] struct {
	conn  *Connection
	call  *schema.ProcedureCall
	err   error
	codec Codec[T]
}

// NewCall builds a call of a procedure that returns a value. The generated packages call it.
func NewCall[T any](conn *Connection, service, procedure string, codec Codec[T], args ...Argument) Call[T] {
	call, err := procedureCall(service, procedure, args)
	return Call[T]{conn: conn, call: call, err: err, codec: codec}
}

// NewVoidCall builds a call of a procedure that returns nothing. A stream of it runs the call
// on each update, for its effects. The generated packages call it.
func NewVoidCall(conn *Connection, service, procedure string, args ...Argument) Call[struct{}] {
	return NewCall(conn, service, procedure, noneCodec, args...)
}

func (c Call[T]) procedureCall() (*schema.ProcedureCall, error) {
	return c.call, c.err
}

// The state of a stream, which the copies of its handle share
type streamState struct {
	conn *Connection
	id   uint64
	// Decodes the value of an update
	decode func(*schema.ProcedureResult) (any, error)

	mu sync.Mutex
	// Closed on the next change, to wake the goroutines waiting on the stream. Nil while no
	// goroutine waits.
	changed chan struct{}
	value   any
	// The error a read of the value returns, for a null the stream's type cannot hold
	valueErr error
	// The number of values the stream has had, and the number read or waited for
	version, seen uint64
	// The number of true values, an event's firings, and the number waited for
	firings, seenFirings uint64
	// The error that ended the stream, and whether a remove or a close ended it, which
	// discards an unseen firing
	err       error
	discarded bool
	rate      float32
	// The update channels, called with each value or a null's error, and closed as the stream
	// ends
	listeners []listener
}

// An update channel's functions. send takes a value, or the error of a value, and close the
// error that ended the stream, or nil for a close.
type listener struct {
	send  func(value any, err error)
	close func(err error)
}

func newStreamState[T any](conn *Connection, codec Codec[T]) *streamState {
	return &streamState{conn: conn, decode: func(r *schema.ProcedureResult) (any, error) {
		return decodeResult(conn, codec, r)
	}}
}

// Wakes the goroutines waiting on the stream. Called with the stream locked.
func (s *streamState) broadcast() {
	if s.changed != nil {
		close(s.changed)
		s.changed = nil
	}
}

// Waits until ready returns true or an error, or the context ends. Called with the stream
// locked, and returns with it locked.
func (s *streamState) await(ctx context.Context, ready func() (bool, error)) error {
	for {
		if done, err := ready(); done || err != nil {
			return err
		}
		if s.changed == nil {
			s.changed = make(chan struct{})
		}
		changed := s.changed
		s.mu.Unlock()
		select {
		case <-changed:
			s.mu.Lock()
		case <-ctx.Done():
			s.mu.Lock()
			return ctx.Err()
		}
	}
}

// Takes a result of the stream. An error ends the stream, and a value that fails to decode is
// dropped. A null the stream's type cannot hold is a value whose read returns the error.
func (s *streamState) apply(result *schema.ProcedureResult) {
	if result.Error != nil {
		s.end(serverError(result.Error), false)
		return
	}
	value, err := s.decode(result)
	if err != nil && !result.IsNull {
		return
	}
	s.mu.Lock()
	defer s.mu.Unlock()
	if s.err != nil {
		return
	}
	s.value = value
	s.valueErr = err
	s.version++
	if fired, ok := value.(bool); ok && fired {
		s.firings++
	}
	s.broadcast()
	for _, l := range s.listeners {
		l.send(value, err)
	}
}

// Ends the stream with an error, unless it has ended already. A remove or a close discards an
// unseen firing.
func (s *streamState) end(err error, discard bool) {
	s.mu.Lock()
	defer s.mu.Unlock()
	s.endLocked(err, discard)
}

func (s *streamState) endLocked(err error, discard bool) {
	if s.err != nil {
		return
	}
	s.err = err
	s.discarded = discard
	s.broadcast()
	for _, l := range s.listeners {
		l.close(s.finalErr())
	}
	s.listeners = nil
}

// The error an update channel gets as its last update: the error that ended the stream, or
// nil for a close, which gives the channel no last update. Called with the stream locked.
func (s *streamState) finalErr() error {
	if s.discarded {
		return nil
	}
	return s.err
}

// Registers a stream the server added, so that its updates reach it. A connection that has
// ended ends the stream.
func (c *Connection) register(s *streamState) {
	c.mu.Lock()
	err := c.err
	if err == nil {
		c.streams[s.id] = s
	}
	c.mu.Unlock()
	if err != nil {
		s.end(err, false)
	}
}

// Passes each result of a stream update to its stream. An update for an id the client holds
// no stream for is dropped. An error ends the stream, which the server has removed.
func (c *Connection) update(update *schema.StreamUpdate) {
	streams := make([]*streamState, len(update.Results))
	c.mu.Lock()
	for i, result := range update.Results {
		streams[i] = c.streams[result.Id]
	}
	c.mu.Unlock()
	for i, result := range update.Results {
		if s := streams[i]; s != nil && result.Result != nil {
			s.apply(result.Result)
			if result.Result.Error != nil {
				c.forget(s)
			}
		}
	}
}

// Stops passing updates to a stream
func (c *Connection) forget(s *streamState) {
	c.mu.Lock()
	if c.streams[s.id] == s {
		delete(c.streams, s.id)
	}
	c.mu.Unlock()
}

// Adds a stream with a call of a procedure that returns its id, registering it as the
// response arrives
func addStream(ctx context.Context, conn *Connection, s *streamState, service, procedure string, args ...Argument) error {
	_, err := invoke(ctx, conn, service, procedure, Uint64, func(id uint64) {
		s.id = id
		conn.register(s)
	}, args)
	return err
}

// Update is an update of a stream: its new value, or the error a Get would return.
type Update[T any] struct {
	Value T
	Err   error
}

// Stream is a stream of the value of a call, which the server sends on each update. Copies of
// a *Stream are the one stream. Its methods are safe for concurrent use.
type Stream[T any] struct {
	state   *streamState
	once    sync.Once
	updates chan Update[T]
}

// AddStream adds a stream of a call, such as flight.MeanAltitudeCall(), over the call's
// connection. The stream runs until it is removed or the connection ends.
func AddStream[T any](ctx context.Context, call Call[T]) (*Stream[T], error) {
	if call.err != nil {
		return nil, call.err
	}
	s := newStreamState(call.conn, call.codec)
	err := addStream(ctx, call.conn, s, "KRPC", "AddStream", Arg[Procedure](0, ProcedureCodec, call))
	if err != nil {
		return nil, err
	}
	return &Stream[T]{state: s}, nil
}

// Get is the stream's latest value. Before the first value, it waits for it until the context
// ends, and returns the context's error if it ends first. Once the stream has a value, Get
// returns at once. It returns the error that ended the stream once it has ended.
func (s *Stream[T]) Get(ctx context.Context) (T, error) {
	var zero T
	st := s.state
	st.mu.Lock()
	defer st.mu.Unlock()
	err := st.await(ctx, func() (bool, error) { return st.version > 0, st.err })
	if err != nil {
		return zero, err
	}
	st.seen = st.version
	if st.valueErr != nil {
		return zero, st.valueErr
	}
	return st.value.(T), nil
}

// Wait waits for the stream's next value. It returns at once when the stream has a value that
// has not been read or waited for. It returns the context's error when the context ends first,
// and the error that ended the stream once it has ended.
func (s *Stream[T]) Wait(ctx context.Context) error {
	st := s.state
	st.mu.Lock()
	defer st.mu.Unlock()
	// The values seen when the wait began, so that each of several waits returns on a value
	seen := st.seen
	return st.await(ctx, func() (bool, error) {
		if st.err != nil {
			return false, st.err
		}
		if st.version > seen {
			st.seen = max(st.seen, st.version)
			return true, nil
		}
		return false, nil
	})
}

// Updates is a channel that holds the stream's latest update: a value, or the error a Get
// would return. It has one slot, and a new update replaces one not yet received. An error
// that ends the stream is the channel's last update, after which it closes, and a Close of the
// stream or the connection closes it. Each call returns the same channel, which has one
// reader.
func (s *Stream[T]) Updates() <-chan Update[T] {
	s.once.Do(func() {
		s.updates = make(chan Update[T], 1)
		st := s.state
		st.mu.Lock()
		defer st.mu.Unlock()
		send := func(v any, err error) {
			update := Update[T]{Err: err}
			if err == nil {
				update.Value = v.(T)
			}
			select {
			case <-s.updates:
			default:
			}
			s.updates <- update
		}
		end := func(err error) {
			if err != nil {
				send(nil, err)
			}
			close(s.updates)
		}
		if st.err != nil {
			end(st.finalErr())
			return
		}
		if st.version > 0 {
			send(st.value, st.valueErr)
		}
		st.listeners = append(st.listeners, listener{send: send, close: end})
	})
	return s.updates
}

// Rate is the stream's rate, in Hertz. Zero is no limit.
func (s *Stream[T]) Rate() float32 {
	s.state.mu.Lock()
	defer s.state.mu.Unlock()
	return s.state.rate
}

// SetRate sets the stream's rate, in Hertz. Zero is no limit.
func (s *Stream[T]) SetRate(ctx context.Context, rate float32) error {
	st := s.state
	err := InvokeVoid(ctx, st.conn, "KRPC", "SetStreamRate",
		Arg(0, Uint64, st.id), Arg(1, Float, rate))
	if err != nil {
		return err
	}
	st.mu.Lock()
	st.rate = rate
	st.mu.Unlock()
	return nil
}

// Close removes the stream, and waits for the server to remove it. The stream ends at once:
// Get and Wait return a *StreamError, and the Updates channel closes. Close of a stream that
// has ended returns nil at once, and an error that ended it stays the error Get returns.
func (s *Stream[T]) Close() error {
	return s.state.close()
}

// Removes the stream on the server, unless it has ended
func (st *streamState) close() error {
	st.mu.Lock()
	if st.err != nil {
		st.mu.Unlock()
		return nil
	}
	st.endLocked(&StreamError{Message: "the stream was removed"}, true)
	st.mu.Unlock()
	st.conn.forget(st)
	return st.conn.removeStream(context.Background(), st.id)
}

// Event is an event, which fires each time its stream's value becomes true. Copies of an
// *Event are the one event. Its methods are safe for concurrent use.
type Event struct {
	stream  *Stream[bool]
	once    sync.Once
	updates chan Update[struct{}]
}

// InvokeEvent calls a procedure that returns an event. The generated packages call it.
func InvokeEvent(ctx context.Context, conn *Connection, service, procedure string, args ...Argument) (*Event, error) {
	s := newStreamState(conn, Bool)
	if err := addStream(ctx, conn, s, service, procedure, args...); err != nil {
		return nil, err
	}
	return &Event{stream: &Stream[bool]{state: s}}, nil
}

// Stream is the event's stream, of a bool that is false until the event fires.
func (e *Event) Stream() *Stream[bool] {
	return e.stream
}

// Wait waits for the event to fire. It returns at once for a firing that has not been waited
// for, which several firings make one of. It returns the context's error when the context ends
// first, and the error that ended the event once it has ended and has no firing left.
func (e *Event) Wait(ctx context.Context) error {
	st := e.stream.state
	st.mu.Lock()
	defer st.mu.Unlock()
	// The firings seen when the wait began, so that each of several waits returns on a firing
	seen := st.seenFirings
	return st.await(ctx, func() (bool, error) {
		if !st.discarded && st.firings > seen {
			st.seenFirings = max(st.seenFirings, st.firings)
			return true, nil
		}
		return false, st.err
	})
}

// Updates is a channel that receives an update when the event fires. Firings not yet received
// make one update. A firing that no wait has seen gives the channel
// its first update, and is then seen. An error that ends the event is the channel's last
// update, after which it closes, and a Close of the event or the connection closes it. Each
// call returns the same channel, which has one reader.
func (e *Event) Updates() <-chan Update[struct{}] {
	e.once.Do(func() {
		// A slot for a firing, and one for the error that ends the event, so that neither
		// takes the other's place
		e.updates = make(chan Update[struct{}], 2)
		st := e.stream.state
		st.mu.Lock()
		defer st.mu.Unlock()
		end := func(err error) {
			if err != nil {
				e.updates <- Update[struct{}]{Err: err}
			}
			close(e.updates)
		}
		if st.firings > st.seenFirings && !st.discarded {
			st.seenFirings = st.firings
			e.updates <- Update[struct{}]{}
		}
		if st.err != nil {
			end(st.finalErr())
			return
		}
		st.listeners = append(st.listeners, listener{
			// Only this goroutine sends, with the stream locked, so an empty channel stays
			// empty until the send
			send: func(v any, _ error) {
				if fired, _ := v.(bool); fired && len(e.updates) == 0 {
					e.updates <- Update[struct{}]{}
				}
			},
			close: end,
		})
	})
	return e.updates
}

// Close removes the event, and waits for the server to remove it. Waiting on it then returns
// a *StreamError, and the Updates channel closes. Close of an event that has ended
// returns nil at once.
func (e *Event) Close() error {
	return e.stream.state.close()
}
