// [docs]
package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "pitch hold"}))
	defer conn.Close()
	k := krpc.New(conn)
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	control := must(vessel.Control(ctx))
	if err := hold(ctx, k, vessel, control); err != nil {
		log.Print(err)
	}
	k.ReleaseTick(ctx)
	control.SetPitch(ctx, 0)
}

func hold(ctx context.Context, k *krpc.Service, vessel spacecenter.Vessel,
	control spacecenter.Control) error {
	var targetPitch float32 = 45
	for range 500 {
		if err := k.NextTick(ctx); err != nil {
			return err
		}
		flight, err := vessel.Flight(ctx)
		if err != nil {
			return err
		}
		pitch, err := flight.Pitch(ctx)
		if err != nil {
			return err
		}
		pitchError := targetPitch - pitch
		input := max(-1, min(1, 0.05*pitchError))
		if err := control.SetPitch(ctx, input); err != nil {
			return err
		}
	}
	return nil
}

// [/docs]

// The value of a call, exiting on an error
func must[T any](value T, err error) T {
	check(err)
	return value
}

// Exits on an error
func check(err error) {
	if err != nil {
		log.Fatal(err)
	}
}
