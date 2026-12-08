// Package faults holds the faults the conformance testee arms in the client, to test how it
// handles a failed write.
package faults

import (
	"errors"
	"sync/atomic"
)

// The message of the armed write fault, or nil when none is armed
var writeFault atomic.Pointer[string]

// ArmWriteFault makes the client's next write fail with an error with the given message.
func ArmWriteFault(message string) {
	writeFault.Store(&message)
}

// TakeWriteFault disarms the write fault, and returns its error, or nil when none is armed.
func TakeWriteFault() error {
	if message := writeFault.Swap(nil); message != nil {
		return errors.New(*message)
	}
	return nil
}
