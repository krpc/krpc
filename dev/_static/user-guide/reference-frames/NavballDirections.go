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
		Name: "Navball directions",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ap := must(vessel.AutoPilot(ctx))
	frame := must(vessel.SurfaceReferenceFrame(ctx))
	check(ap.SetReferenceFrame(ctx, frame))
	check(ap.SetEngaged(ctx, true))
	point := func(direction vector) {
		check(ap.SetTargetDirection(ctx, direction))
		check(ap.Wait(ctx))
	}
	// Point the vessel north on the navball, with a pitch of 0 degrees
	point(vector{0, 1, 0})
	// Point the vessel vertically upwards on the navball
	point(vector{1, 0, 0})
	// Point the vessel west (heading of 270 degrees),
	// with a pitch of 0 degrees
	point(vector{0, 0, -1})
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
