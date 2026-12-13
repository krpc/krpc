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
	// [docs]
	frame := must(vessel.SurfaceReferenceFrame(ctx))
	flight := must(vessel.Flight(
		ctx, spacecenter.WithReferenceFrame(frame)))
	// nil while the vessel is out of the water
	centerOfBuoyancy := must(flight.CenterOfBuoyancy(ctx))
	centerOfMass := must(flight.CenterOfMass(ctx))
	// [/docs]
	if centerOfBuoyancy != nil {
		fmt.Printf("Trim north = %.2f m, east = %.2f m\n",
			centerOfBuoyancy[1]-centerOfMass[1],
			centerOfBuoyancy[2]-centerOfMass[2])
	}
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
