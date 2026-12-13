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
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	flight := must(vessel.Flight(ctx))
	displacement := must(flight.Displacement(ctx))
	density := must(body.OceanDensity(ctx))
	gravity := must(body.SurfaceGravity(ctx))
	buoyancy := must(flight.BuoyantForceAt(ctx, density, gravity))
	// [/docs]
	fmt.Printf("Displacement = %.1f m^3, buoyancy = %.0f N\n",
		displacement, buoyancy)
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
