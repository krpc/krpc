package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

type vector = [3]float64

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Surface prograde",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ap := must(vessel.AutoPilot(ctx))
	frame := must(vessel.SurfaceVelocityReferenceFrame(ctx))
	check(ap.SetReferenceFrame(ctx, frame))
	check(ap.SetTargetDirection(ctx,
		vector{0, 1, 0}))
	check(ap.SetEngaged(ctx, true))
	check(ap.Wait(ctx))
	check(ap.SetEngaged(ctx, false))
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
