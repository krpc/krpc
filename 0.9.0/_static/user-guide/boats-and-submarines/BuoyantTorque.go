package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	frame := must(vessel.SurfaceReferenceFrame(ctx))
	flight := must(vessel.Flight(
		ctx, spacecenter.WithReferenceFrame(frame)))
	density := must(body.OceanDensity(ctx))
	gravity := must(body.SurfaceGravity(ctx))
	// [docs]
	torque := must(flight.BuoyantTorqueAt(ctx, density, gravity))
	// [/docs]
	fmt.Printf("Torque = (%.0f, %.0f, %.0f) N m\n",
		torque[0], torque[1], torque[2])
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
