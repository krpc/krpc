package main

import (
	"context"
	"fmt"
	"log"
	"math"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Buoyancy Trim"}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	hasOcean := must(body.HasOcean(ctx))
	if !hasOcean {
		name, _ := body.Name(ctx)
		log.Fatal(name, " has no ocean")
	}
	frame := must(vessel.SurfaceReferenceFrame(ctx))
	flight := must(vessel.Flight(ctx,
		spacecenter.WithReferenceFrame(frame)))
	// The fully submerged figures, which do not depend on where the
	// vessel is
	density := must(body.OceanDensity(ctx))
	gravity := must(body.SurfaceGravity(ctx))
	buoyancy := must(flight.BuoyantForceAt(ctx, density, gravity))
	torque := must(flight.BuoyantTorqueAt(ctx, density, gravity))
	mass := must(vessel.Mass(ctx))
	weight := float64(mass) * gravity
	torqueSize := math.Sqrt(torque[0]*torque[0] +
		torque[1]*torque[1] + torque[2]*torque[2])
	displacement := must(flight.Displacement(ctx))
	fmt.Printf("Displacement:  %.1f m^3\n", displacement)
	fmt.Printf("Buoyancy:      %.0f N fully submerged\n", buoyancy)
	fmt.Printf("Weight:        %.0f N\n", weight)
	fmt.Printf("Floats:        %t\n", buoyancy > weight)
	fmt.Printf("Torque:        %.0f N m fully submerged\n", torqueSize)
	// The trim, read in the surface reference frame. Its x axis points
	// up, so the y and z axes span the horizontal. A horizontal offset
	// between the two centers tips the hull until they line up again.
	centerOfBuoyancy := must(flight.CenterOfBuoyancy(ctx))
	if centerOfBuoyancy == nil {
		fmt.Println("Trim:          vessel is out of the water")
		return
	}
	centerOfMass := must(flight.CenterOfMass(ctx))
	submerged := must(flight.SubmergedPortion(ctx))
	north := centerOfBuoyancy[1] - centerOfMass[1]
	east := centerOfBuoyancy[2] - centerOfMass[2]
	fmt.Printf("Submerged:     %.0f%%\n", 100*submerged)
	fmt.Printf("Trim:          %.2f m horizontally\n",
		math.Hypot(north, east))
	fmt.Printf("Trim north:    %+.2f m\n", north)
	fmt.Printf("Trim east:     %+.2f m\n", east)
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
