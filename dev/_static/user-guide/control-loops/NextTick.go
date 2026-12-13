package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func controlLaw(pitch float32) float32 {
	return 0.05 * (45 - pitch)
}

func steer(ctx context.Context, vessel spacecenter.Vessel) error {
	flight, err := vessel.Flight(ctx)
	if err != nil {
		return err
	}
	pitch, err := flight.Pitch(ctx)
	if err != nil {
		return err
	}
	control, err := vessel.Control(ctx)
	if err != nil {
		return err
	}
	return control.SetPitch(ctx, controlLaw(pitch))
}

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	k := krpc.New(conn)
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	// [docs]
	for {
		err := k.NextTick(ctx)
		if err == nil {
			err = steer(ctx, vessel)
		}
		if err != nil {
			// log.Fatal exits without running deferred calls
			k.ReleaseTick(ctx)
			log.Fatal(err)
		}
	}
	// [/docs]
}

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
