package krpc

import (
	"context"
	"errors"
	"testing"
	"time"

	"github.com/krpc/krpc-go/internal/schema"
)

// A stream of sint32 with no connection, fed results by the test
func testStream() *Stream[int32] {
	s := newStreamState(nil, Sint32)
	return &Stream[int32]{state: s}
}

func value(v int32) *schema.ProcedureResult {
	data, _ := Sint32.Encode(v)
	return &schema.ProcedureResult{Value: data}
}

func TestUpdatesHoldTheLatestValue(t *testing.T) {
	s := testStream()
	updates := s.Updates()
	for i := range int32(3) {
		s.state.apply(value(i))
	}
	// A slow reader receives the latest value, and nothing is queued behind it
	if u := <-updates; u.Value != 2 || u.Err != nil {
		t.Errorf("received %v, where 2 is the latest", u)
	}
	select {
	case u := <-updates:
		t.Errorf("received a second update %v", u)
	default:
	}
	// An error that ends the stream is the last update
	s.state.end(&StreamError{Message: "ended by the test"}, false)
	if u, ok := <-updates; !ok || u.Err == nil {
		t.Errorf("received %v, %v, where the error is the last update", u, ok)
	}
	if _, ok := <-updates; ok {
		t.Error("the channel is open after the stream ended")
	}
}

func TestCloseClosesUpdates(t *testing.T) {
	s := testStream()
	updates := s.Updates()
	s.state.apply(value(1))
	<-updates
	// A close ends the channel with no last update
	s.state.end(&StreamError{Message: "removed by the test"}, true)
	if u, ok := <-updates; ok {
		t.Errorf("received %v after a close", u)
	}
	var streamErr *StreamError
	if _, err := s.Get(context.Background()); !errors.As(err, &streamErr) {
		t.Errorf("Get after a close returned %v", err)
	}
}

func TestGetWaitsForTheFirstValue(t *testing.T) {
	s := testStream()
	ctx, cancel := context.WithTimeout(context.Background(), time.Millisecond)
	defer cancel()
	if _, err := s.Get(ctx); !errors.Is(err, context.DeadlineExceeded) {
		t.Errorf("Get with no value returned %v", err)
	}
	s.state.apply(value(5))
	// Once the stream has a value, Get returns it whatever the context
	if v, err := s.Get(ctx); err != nil || v != 5 {
		t.Errorf("Get returned %d, %v", v, err)
	}
}

func TestUpdatesStartWithTheCurrentValue(t *testing.T) {
	s := testStream()
	s.state.apply(value(7))
	if u := <-s.Updates(); u.Value != 7 {
		t.Errorf("received %v", u)
	}
	if s.Updates() != s.Updates() {
		t.Error("each call returns a new channel")
	}
}

func TestWait(t *testing.T) {
	s := testStream()
	s.state.apply(value(1))
	// An unread value is new to a wait, and then it is not
	if err := s.Wait(context.Background()); err != nil {
		t.Fatal(err)
	}
	ctx, cancel := context.WithTimeout(context.Background(), time.Millisecond)
	defer cancel()
	if err := s.Wait(ctx); !errors.Is(err, context.DeadlineExceeded) {
		t.Errorf("a wait with no new value returned %v", err)
	}
	done := make(chan error)
	for range 2 {
		go func() { done <- s.Wait(context.Background()) }()
	}
	time.Sleep(10 * time.Millisecond)
	s.state.apply(value(2))
	for range 2 {
		if err := <-done; err != nil {
			t.Error(err)
		}
	}
}

func TestEventFirings(t *testing.T) {
	e, firing := testEvent()
	updates := e.Updates()
	// Two firings before a wait make it return once
	e.stream.state.apply(firing)
	e.stream.state.apply(firing)
	if err := e.Wait(context.Background()); err != nil {
		t.Fatal(err)
	}
	ctx, cancel := context.WithTimeout(context.Background(), time.Millisecond)
	defer cancel()
	if err := e.Wait(ctx); !errors.Is(err, context.DeadlineExceeded) {
		t.Errorf("a second wait returned %v", err)
	}
	<-updates
	select {
	case <-updates:
		t.Error("the firings made two values on the channel")
	default:
	}
}

// An event of a test stream, and the encoded firing it takes
func testEvent() (*Event, *schema.ProcedureResult) {
	s := newStreamState(nil, Bool)
	data, _ := Bool.Encode(true)
	return &Event{stream: &Stream[bool]{state: s}}, &schema.ProcedureResult{Value: data}
}

func TestUpdatesAfterAnUnseenFiring(t *testing.T) {
	for _, ended := range []bool{false, true} {
		e, firing := testEvent()
		e.stream.state.apply(firing)
		if ended {
			e.stream.state.end(&StreamError{Message: "ended by the test"}, false)
		}
		// The firing came before the channel, and the server sends no second one
		if u, ok := <-e.Updates(); !ok || u.Err != nil {
			t.Errorf("ended %v: the channel received %v, %v for the unseen firing", ended, u, ok)
		}
		// The channel takes the firing, so a wait has none left
		ctx, cancel := context.WithTimeout(context.Background(), time.Millisecond)
		if err := e.Wait(ctx); err == nil {
			t.Errorf("ended %v: a wait returned for the firing the channel took", ended)
		}
		cancel()
	}
}

func TestUpdatesAfterASeenFiring(t *testing.T) {
	e, firing := testEvent()
	e.stream.state.apply(firing)
	if err := e.Wait(context.Background()); err != nil {
		t.Fatal(err)
	}
	select {
	case <-e.Updates():
		t.Error("the channel received a firing a wait had seen")
	default:
	}
}

func TestServerErrorForgetsTheStream(t *testing.T) {
	c := newConn(nil, 0)
	s := newStreamState(c, Sint32)
	s.id = 3
	c.register(s)
	c.update(&schema.StreamUpdate{Results: []*schema.StreamResult{{
		Id:     3,
		Result: &schema.ProcedureResult{Error: &schema.Error{Description: "ended by the test"}},
	}}})
	if _, ok := c.streams[3]; ok {
		t.Error("the client holds a stream the server ended")
	}
	if s.err == nil {
		t.Error("the error did not end the stream")
	}
}

func TestNullTheTypeCannotHold(t *testing.T) {
	s := testStream()
	updates := s.Updates()
	s.state.apply(&schema.ProcedureResult{IsNull: true})
	// The null is the stream's value, which reads as an error, as the channel receives it
	if _, err := s.Get(context.Background()); err == nil {
		t.Error("a read of a null the type cannot hold returned no error")
	}
	if u := <-updates; u.Err == nil {
		t.Errorf("the channel received %v for the null", u)
	}
	s.state.apply(value(4))
	if v, err := s.Get(context.Background()); err != nil || v != 4 {
		t.Errorf("read %d, %v after the null", v, err)
	}
}
