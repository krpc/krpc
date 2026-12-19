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
	// 80 degrees above the horizon, facing east
	check(ap.TargetPitchAndHeading(ctx, 80, 90))
	check(ap.SetEngaged(ctx, true))
	// blocks until the vessel has settled on the target
	check(ap.Wait(ctx))
	check(ap.SetEngaged(ctx, false))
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
