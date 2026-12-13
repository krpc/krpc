package main

import (
	"context"
	"log"
	"math"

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
	type vector = [3]float64
	// north, in the surface frame, off the flight path
	up := vector{0, 1, 0}
	// straight up at the pad, roof toward north
	check(ap.SetDirectionAndUp(ctx, vector{1, 0, 0}, up))
	check(ap.SetEngaged(ctx, true))
	check(ap.Wait(ctx))
	// ease over to the eastern horizon; roll stays defined through vertical
	for i := 1; i <= 90; i++ {
		pitch := float64(90-i) * math.Pi / 180 // 89 down to 0 degrees
		direction := vector{math.Sin(pitch), 0, math.Cos(pitch)}
		check(ap.SetDirectionAndUp(ctx, direction, up))
		check(ap.Wait(ctx))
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
