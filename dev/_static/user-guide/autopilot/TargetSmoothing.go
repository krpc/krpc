package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	// [docs]
	ap := must(vessel.AutoPilot(ctx))
	frame := must(vessel.SurfaceReferenceFrame(ctx))
	check(ap.SetReferenceFrame(ctx, frame))
	// start pointing straight up
	check(ap.TargetPitchAndHeading(ctx, 90, 90))
	check(ap.SetEngaged(ctx, true))
	check(ap.Wait(ctx))
	// ease a 10 degree pitch-over, 90 to 80, in over 20 seconds
	check(ap.SetTargetSmoothingTime(ctx, 20))
	check(ap.TargetPitchAndHeading(ctx, 80, 90))
	// returns once the 80 degree target is reached
	check(ap.Wait(ctx))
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
