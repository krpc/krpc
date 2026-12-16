// Command conformance is the conformance testee for the Go client. It reads commands from the
// conformance driver on standard input, runs them against the client, and writes the replies
// to standard output. See testee.proto in the conformance suite for the protocol.
//
// Each task the driver names is a goroutine, which runs the task's commands in order. An
// interrupt cancels the context of the task's running command.
package main

import (
	"bufio"
	"context"
	"errors"
	"fmt"
	"math"
	"net"
	"os"
	"strconv"
	"strings"
	"sync"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/conformance/testee"
	"github.com/krpc/krpc-go/internal/faults"
	"google.golang.org/protobuf/encoding/protojson"
)

var profiles = []string{
	"core",
	"error-types",
	"defaults",
	"skipped-arguments",
	"streams",
	"events",
	"functions",
	"function-types",
	"connections",
	"inheritance",
	"concurrency",
	"bound-classes",
	"ordering",
}

var protocols = []string{"tcpip", "localsocket"}

// The name the replies give the default task
const defaultTask = "main"

// Writes messages to the driver, each whole on a line
var output struct {
	sync.Mutex
	w *bufio.Writer
}

func write(message *testee.Output) {
	data, err := protojson.MarshalOptions{}.Marshal(message)
	if err != nil {
		panic(err)
	}
	output.Lock()
	defer output.Unlock()
	output.w.Write(data)
	output.w.WriteByte('\n')
	output.w.Flush()
}

// A task runs its commands in order, each with a context an interrupt cancels
type task struct {
	name     string
	commands chan *testee.Command
	mu       sync.Mutex
	cancel   context.CancelFunc
}

func (t *task) run(wg *sync.WaitGroup) {
	defer wg.Done()
	for command := range t.commands {
		ctx, cancel := context.WithCancel(context.Background())
		t.mu.Lock()
		t.cancel = cancel
		t.mu.Unlock()
		reply := run(ctx, command)
		reply.Task = t.name
		t.mu.Lock()
		t.cancel = nil
		t.mu.Unlock()
		cancel()
		write(&testee.Output{Content: &testee.Output_Reply{Reply: reply}})
	}
}

func (t *task) interrupt() {
	t.mu.Lock()
	defer t.mu.Unlock()
	if t.cancel != nil {
		t.cancel()
	}
}

func main() {
	output.w = bufio.NewWriter(os.Stdout)
	write(&testee.Output{Content: &testee.Output_Hello{Hello: &testee.Hello{
		Client:    "go",
		Profiles:  profiles,
		Protocols: protocols,
	}}})

	tasks := map[string]*task{}
	var wg sync.WaitGroup
	input := bufio.NewScanner(os.Stdin)
	input.Buffer(make([]byte, 1<<20), 64<<20)
	for input.Scan() {
		command := &testee.Command{}
		if err := protojson.Unmarshal(input.Bytes(), command); err != nil {
			fmt.Fprintln(os.Stderr, "malformed command:", err)
			os.Exit(1)
		}
		if interrupt := command.GetInterrupt(); interrupt != nil {
			// Run here, as the task to interrupt is busy
			if t, ok := tasks[interrupt.Task]; ok {
				t.interrupt()
			}
			write(&testee.Output{Content: &testee.Output_Reply{Reply: &testee.Reply{
				Id: command.Id, Result: &testee.Reply_Value{Value: &testee.Value{}},
			}}})
			continue
		}
		t, ok := tasks[command.Task]
		if !ok {
			name := command.Task
			if name == "" {
				name = defaultTask
			}
			t = &task{name: name, commands: make(chan *testee.Command, 1024)}
			tasks[command.Task] = t
			wg.Add(1)
			go t.run(&wg)
		}
		t.commands <- command
	}
	for _, t := range tasks {
		close(t.commands)
	}
	wg.Wait()
	closeAll()
}

// The connections, by the driver's name for each
var connections = struct {
	sync.Mutex
	byName map[string]*krpc.Connection
}{byName: map[string]*krpc.Connection{}}

func connected(command *testee.Command) (*krpc.Connection, error) {
	connections.Lock()
	defer connections.Unlock()
	conn, ok := connections.byName[command.Connection]
	if !ok {
		return nil, errors.New("not connected")
	}
	return conn, nil
}

func closeAll() {
	connections.Lock()
	defer connections.Unlock()
	for _, conn := range connections.byName {
		conn.Close()
	}
}

func run(ctx context.Context, command *testee.Command) (reply *testee.Reply) {
	reply = &testee.Reply{Id: command.Id}
	value, err := dispatch(ctx, command, reply)
	if err != nil {
		reply.Result = &testee.Reply_Error{Error: toError(err)}
	} else if value != nil {
		reply.Result = &testee.Reply_Value{Value: value}
	}
	return reply
}

func dispatch(ctx context.Context, command *testee.Command, reply *testee.Reply) (*testee.Value, error) {
	if value, ok, err := streamCommand(ctx, command, reply); ok {
		return value, err
	}
	if value, ok, err := functionCommand(ctx, command, reply); ok {
		return value, err
	}
	switch c := command.Command.(type) {
	case *testee.Command_Connect:
		return resultNone(), connect(ctx, command.Connection, c.Connect)
	case *testee.Command_Close:
		if c.Close.Interrupted {
			return nil, unsupported("Go has no interrupt of a goroutine")
		}
		conn, err := connected(command)
		if err != nil {
			return nil, err
		}
		return resultNone(), conn.Close()
	case *testee.Command_Invoke:
		conn, err := connected(command)
		if err != nil {
			return nil, err
		}
		return invoke(ctx, conn, c.Invoke)
	case *testee.Command_Compare:
		return compare(c.Compare.A, c.Compare.B)
	case *testee.Command_Order:
		return order(c.Order.A, c.Order.B)
	case *testee.Command_Hash:
		// Go has no hash of a value
		return resultNull(), nil
	case *testee.Command_ObjectId:
		obj, err := argAnyObject(c.ObjectId.A)
		if err != nil {
			return nil, err
		}
		if obj.IsNull() {
			return nil, &krpc.UsageError{Message: "a null object has no id"}
		}
		return resultUint64(obj.ID()), nil
	case *testee.Command_Members:
		// The stubs are compiled from the service definitions
		return resultNull(), nil
	case *testee.Command_Encode:
		return encode(c.Encode)
	case *testee.Command_Decode:
		// Values with no objects decode without a connection
		conn, _ := connected(command)
		return decode(conn, c.Decode)
	case *testee.Command_FlagsUnion:
		a, b, err := flags(c.FlagsUnion.A, c.FlagsUnion.B)
		if err != nil {
			return nil, err
		}
		return resultFlags(a | b), nil
	case *testee.Command_FlagsContains:
		a, b, err := flags(c.FlagsContains.A, c.FlagsContains.B)
		if err != nil {
			return nil, err
		}
		return resultBool(a&b == b), nil
	case *testee.Command_FlagsDifference:
		a, b, err := flags(c.FlagsDifference.A, c.FlagsDifference.B)
		if err != nil {
			return nil, err
		}
		return resultFlags(a &^ b), nil
	case *testee.Command_FailWrite:
		faults.ArmWriteFault(c.FailWrite.Message)
		return resultNone(), nil
	case *testee.Command_Pause:
		return nil, errors.New("the client has no race points")
	case *testee.Command_DeprecationSignals:
		return deprecation(c.DeprecationSignals)
	}
	return nil, unsupported(fmt.Sprintf("the testee has no command %T", command.Command))
}

func connect(ctx context.Context, name string, c *testee.Connect) error {
	var closed []*krpc.Connection
	connections.Lock()
	if name == "" {
		for _, conn := range connections.byName {
			closed = append(closed, conn)
		}
		connections.byName = map[string]*krpc.Connection{}
	} else if conn, ok := connections.byName[name]; ok {
		closed = append(closed, conn)
		delete(connections.byName, name)
	}
	connections.Unlock()
	for _, conn := range closed {
		conn.Close()
	}
	if name == "" {
		clearHandles()
		clearStreamHandles()
	}
	if c.ConnectTimeout != nil {
		return unsupported("the dial is bounded by the context and the handshake timeout")
	}
	opts := krpc.Options{Name: c.Name}
	var err error
	if c.HandshakeTimeout != nil {
		if opts.HandshakeTimeout, err = duration(*c.HandshakeTimeout); err != nil {
			return err
		}
	}
	if c.StallTimeout != nil {
		if opts.StallTimeout, err = duration(*c.StallTimeout); err != nil {
			return err
		}
	}
	var conn *krpc.Connection
	switch c.Protocol {
	case "tcpip":
		address := c.Address
		if address == "" {
			address = "127.0.0.1"
		}
		port := c.Port
		if port == 0 {
			port = 50000
		}
		opts.Address = net.JoinHostPort(address, strconv.Itoa(int(port)))
		conn, err = krpc.Connect(ctx, opts)
	case "localsocket":
		opts.Path = c.Path
		conn, err = krpc.ConnectLocal(ctx, opts)
	default:
		return unsupported("unknown protocol " + c.Protocol)
	}
	if err != nil {
		return err
	}
	connections.Lock()
	connections.byName[name] = conn
	connections.Unlock()
	if name == "" {
		setDefaultConnection(conn)
	}
	return nil
}

// A timeout in seconds as the client takes it: infinity is a negative duration, which is no
// limit
func duration(seconds float64) (time.Duration, error) {
	if math.IsNaN(seconds) {
		return 0, unsupported("a time.Duration cannot hold NaN")
	}
	if math.IsInf(seconds, 1) {
		return -1, nil
	}
	if seconds <= 0 {
		return 0, unsupported("a zero or negative time.Duration has a meaning of its own")
	}
	return time.Duration(seconds * float64(time.Second)), nil
}

// The client offers no way to do what a command asks
type unsupportedError struct{ message string }

func (e *unsupportedError) Error() string { return e.message }

// Whether a procedure is a property's setter, named set_X or Class_set_X
func isSetter(procedure string) bool {
	return strings.HasPrefix(procedure, "set_") || strings.Contains(procedure, "_set_")
}

// The reports of staticcheck's deprecation check for a use of a member, which the build records
func deprecation(c *testee.DeprecationSignals) (*testee.Value, error) {
	member := c.Service
	if c.Member != "" {
		member += "." + c.Member
	}
	if c.Use != "" {
		member += ":" + c.Use
	} else if c.Invoke != nil && isSetter(c.Invoke.Procedure) {
		member += ":set"
	}
	signals, ok := deprecationSignals[member]
	if !ok {
		return nil, fmt.Errorf("the testee has no use of %s", member)
	}
	return resultList(resultString)(signals), nil
}

func unsupported(message string) error { return &unsupportedError{message} }

func toError(err error) *testee.Error {
	e := &testee.Error{Message: err.Error(), NativeTypes: nativeTypes(err)}
	var unsupportedErr *unsupportedError
	var streamErr *krpc.StreamError
	var connErr *krpc.ConnectionError
	var encodingErr *krpc.EncodingError
	var usageErr *krpc.UsageError
	var serverErr *krpc.ServerError
	switch {
	case errors.As(err, &unsupportedErr):
		e.Kind = testee.Error_UNSUPPORTED
	case errors.Is(err, context.Canceled):
		e.Kind = testee.Error_INTERRUPT
	case errors.As(err, &streamErr):
		e.Kind = testee.Error_STREAM
	case errors.As(err, &connErr):
		e.Kind = testee.Error_CONNECTION
		e.Status = string(connErr.Status)
		e.Reason = string(connErr.Reason)
	case errors.As(err, &encodingErr):
		e.Kind = testee.Error_ENCODING
	case errors.As(err, &usageErr):
		e.Kind = testee.Error_ARGUMENT
	case errors.As(err, &serverErr):
		e.Kind = testee.Error_SERVER
		e.Service = serverErr.Service
		e.Name = serverErr.Name
	default:
		e.Kind = testee.Error_SERVER
	}
	if cause := errors.Unwrap(err); cause != nil {
		e.Cause = fmt.Sprintf("%T: %v", cause, cause)
	}
	return e
}

// The types an error matches with errors.As: the type of each error in its tree, and the
// client's remote error interface
func nativeTypes(err error) []string {
	var types []string
	var walk func(error)
	walk = func(x error) {
		if x == nil {
			return
		}
		types = append(types, fmt.Sprintf("%T", x))
		switch x := x.(type) {
		case interface{ Unwrap() error }:
			walk(x.Unwrap())
		case interface{ Unwrap() []error }:
			for _, y := range x.Unwrap() {
				walk(y)
			}
		}
	}
	walk(err)
	var remote krpc.RemoteError
	if errors.As(err, &remote) {
		types = append(types, "krpc.RemoteError")
	}
	return types
}
