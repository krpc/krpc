package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func controlLaw(pitch float32) float32 {
	return pitch + 0.05*(45-pitch)
}

func logError(errorAngle, pitch float32) {
	fmt.Println(errorAngle, pitch)
}

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	k := krpc.New(conn)
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ap := must(vessel.AutoPilot(ctx))
	check(ap.SetEngaged(ctx, true))
	flight := must(vessel.Flight(ctx))
	control := must(vessel.Control(ctx))
	// [docs]
	check(ap.SetUpdateMode(ctx, spacecenter.AutoPilotUpdateModeManual))
	// Each tick runs in a function, so that defer releases it
	tick := func() error {
		if err := k.HoldTick(ctx); err != nil {
			return err
		}
		defer k.ReleaseTick(ctx)
		pitch, err := flight.Pitch(ctx)
		if err != nil {
			return err
		}
		err = ap.TargetPitchAndHeading(ctx, controlLaw(pitch), 90)
		if err != nil {
			return err
		}
		if err := ap.Update(ctx); err != nil {
			return err
		}
		errorAngle, err := ap.Error(ctx)
		if err != nil {
			return err
		}
		controlPitch, err := control.Pitch(ctx)
		if err != nil {
			return err
		}
		logError(errorAngle, controlPitch)
		return nil
	}
	for {
		check(tick())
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
