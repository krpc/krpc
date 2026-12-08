package main

import (
	"context"
	"errors"
	"fmt"
	"math"
	"sync"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
)

// A stream the testee holds, with its values converted to Values
type streamHandle interface {
	get(ctx context.Context) (*testee.Value, error)
	wait(ctx context.Context) error
	close() error
	setRate(ctx context.Context, rate float32) error
	rate() float32
	// The client's stream, which the language's equality compares
	client() any
}

type typedStream[T any] struct {
	stream *krpc.Stream[T]
	result func(T) *testee.Value
}

func streamOf[T any](stream *krpc.Stream[T], result func(T) *testee.Value) streamHandle {
	return typedStream[T]{stream, result}
}

func (s typedStream[T]) get(ctx context.Context) (*testee.Value, error) {
	v, err := s.stream.Get(ctx)
	if err != nil {
		return nil, err
	}
	return s.result(v), nil
}

func (s typedStream[T]) wait(ctx context.Context) error { return s.stream.Wait(ctx) }

func (s typedStream[T]) close() error { return s.stream.Close() }

func (s typedStream[T]) setRate(ctx context.Context, rate float32) error {
	return s.stream.SetRate(ctx, rate)
}

func (s typedStream[T]) rate() float32 { return s.stream.Rate() }

func (s typedStream[T]) client() any { return s.stream }

// The value of a stream of a procedure with no return value
func resultVoid(struct{}) *testee.Value { return resultNull() }

// The streams and events the testee holds, by handle. A copy of a handle names the same
// stream or event.
var streams = struct {
	sync.Mutex
	next    uint64
	handles map[uint64]any
}{next: 1, handles: map[uint64]any{}}

func addStreamHandle(x any) uint64 {
	streams.Lock()
	defer streams.Unlock()
	handle := streams.next
	streams.next++
	streams.handles[handle] = x
	return handle
}

func clearStreamHandles() {
	streams.Lock()
	defer streams.Unlock()
	streams.handles = map[uint64]any{}
}

// The stream or event a handle names
func handleAt(handle uint64) (any, error) {
	streams.Lock()
	defer streams.Unlock()
	if x, ok := streams.handles[handle]; ok {
		return x, nil
	}
	return nil, fmt.Errorf("no stream or event with handle %d", handle)
}

func streamAt(handle uint64) (streamHandle, error) {
	x, err := handleAt(handle)
	if s, ok := x.(streamHandle); ok || err != nil {
		return s, err
	}
	return nil, fmt.Errorf("handle %d is an event", handle)
}

func eventAt(handle uint64) (*krpc.Event, error) {
	x, err := handleAt(handle)
	if e, ok := x.(*krpc.Event); ok || err != nil {
		return e, err
	}
	return nil, fmt.Errorf("handle %d is a stream", handle)
}

// The client's stream or event for a handle
func clientAt(handle uint64) (any, error) {
	x, err := handleAt(handle)
	if s, ok := x.(streamHandle); ok {
		return s.client(), nil
	}
	return x, err
}

func resultEvent(e *krpc.Event) *testee.Value {
	return &testee.Value{Value: &testee.Value_Event{Event: addStreamHandle(e)}}
}

func addStream(ctx context.Context, conn *krpc.Connection, c *testee.Invoke) (streamHandle, error) {
	if c.Through != nil {
		return nil, unsupported("Go calls a static method through its package")
	}
	switch c.Service {
	case "KRPC":
		return addStreamKRPC(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	case "TestService":
		return addStreamTestService(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	case "ConformanceService":
		return addStreamConformanceService(ctx, conn, c.Procedure, c.Arguments, c.Bound)
	}
	return nil, unsupported("the testee cannot stream service " + c.Service)
}

// Waits with a timeout in seconds, where none is no deadline. Reports whether the wait
// returned before the timeout.
func waitFor(ctx context.Context, timeout *float64, wait func(context.Context) error) (*testee.Value, error) {
	if timeout != nil && !math.IsInf(*timeout, 1) {
		if math.IsNaN(*timeout) || *timeout < 0 {
			return nil, unsupported("a wait takes a context, whose deadline cannot be negative or NaN")
		}
		var cancel context.CancelFunc
		ctx, cancel = context.WithTimeout(ctx, time.Duration(*timeout*float64(time.Second)))
		defer cancel()
	}
	err := wait(ctx)
	if errors.Is(err, context.DeadlineExceeded) {
		return resultBool(false), nil
	}
	if err != nil {
		return nil, err
	}
	return resultBool(true), nil
}

// Runs a stream or event command
func streamCommand(ctx context.Context, command *testee.Command, reply *testee.Reply) (*testee.Value, bool, error) {
	switch c := command.Command.(type) {
	case *testee.Command_AddStream:
		conn, err := connected(command)
		if err != nil {
			return nil, true, err
		}
		s, err := addStream(ctx, conn, c.AddStream.Invoke)
		if err != nil {
			return nil, true, err
		}
		if c.AddStream.Scoped {
			// The scoping construct of Go is defer
			defer s.close()
			_, err := s.get(ctx)
			return resultNone(), true, err
		}
		reply.Result = &testee.Reply_Stream{Stream: addStreamHandle(s)}
		return nil, true, nil
	case *testee.Command_Get:
		s, err := streamAt(c.Get.Stream)
		if err != nil {
			return nil, true, err
		}
		v, err := s.get(ctx)
		return v, true, err
	case *testee.Command_Wait:
		s, err := streamAt(c.Wait.Stream)
		if err != nil {
			return nil, true, err
		}
		v, err := waitFor(ctx, c.Wait.Timeout, s.wait)
		return v, true, err
	case *testee.Command_SetRate:
		s, err := streamAt(c.SetRate.Stream)
		if err != nil {
			return nil, true, err
		}
		return resultNone(), true, s.setRate(ctx, c.SetRate.Rate)
	case *testee.Command_GetRate:
		s, err := streamAt(c.GetRate.Stream)
		if err != nil {
			return nil, true, err
		}
		return resultFloat(s.rate()), true, nil
	case *testee.Command_Remove:
		x, err := handleAt(c.Remove.Stream)
		switch x := x.(type) {
		case *krpc.Event:
			err = x.Close()
		case streamHandle:
			err = x.close()
		}
		return resultNone(), true, err
	case *testee.Command_WaitEvent:
		e, err := eventAt(c.WaitEvent.Event)
		if err != nil {
			return nil, true, err
		}
		v, err := waitFor(ctx, c.WaitEvent.Timeout, e.Wait)
		return v, true, err
	case *testee.Command_EventStream:
		e, err := eventAt(c.EventStream.Event)
		if err != nil {
			return nil, true, err
		}
		reply.Result = &testee.Reply_Stream{Stream: addStreamHandle(streamOf(e.Stream(), resultBool))}
		return nil, true, nil
	case *testee.Command_ScopeEvent:
		conn, err := connected(command)
		if err != nil {
			return nil, true, err
		}
		v, err := invoke(ctx, conn, c.ScopeEvent.Invoke)
		if err != nil {
			return nil, true, err
		}
		e, err := eventAt(v.GetEvent())
		if err != nil {
			return nil, true, err
		}
		// The scoping construct of Go is defer
		defer e.Close()
		_, err = e.Stream().Get(ctx)
		return resultNone(), true, err
	case *testee.Command_CopyStream:
		x, err := handleAt(c.CopyStream.Stream)
		if err != nil {
			return nil, true, err
		}
		reply.Result = &testee.Reply_Stream{Stream: addStreamHandle(x)}
		return nil, true, nil
	case *testee.Command_DropHandle:
		streams.Lock()
		delete(streams.handles, c.DropHandle.Stream)
		streams.Unlock()
		return resultNone(), true, nil
	case *testee.Command_CompareHandles:
		a, err := clientAt(c.CompareHandles.A)
		if err != nil {
			return nil, true, err
		}
		b, err := clientAt(c.CompareHandles.B)
		if err != nil {
			return nil, true, err
		}
		return resultBool(a == b), true, nil
	case *testee.Command_HashHandle:
		// Go has no hash of a value
		return resultNull(), true, nil
	}
	return nil, false, nil
}
