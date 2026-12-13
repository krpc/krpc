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
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	bodies := must(sc.Bodies(ctx))
	body := bodies["Kerbin"]
	density := must(body.OceanDensity(ctx))
	gravity := must(body.SurfaceGravity(ctx))
	// [docs]
	editor := must(sc.Editor(ctx))
	vessel := must(editor.Vessel(ctx))
	vesselFrame := must(vessel.ReferenceFrame(ctx))
	flight := must(vessel.Flight(ctx,
		spacecenter.WithReferenceFrame(vesselFrame)))
	// The vessel frame's z axis points out of the bottom, so up is its
	// -z axis
	side := math.Sqrt(0.5)
	rotation := [4]float64{0, side, 0, side}
	surface := must(spacecenter.ReferenceFrameCreateRelative(
		ctx, conn, vesselFrame,
		spacecenter.WithReferenceFrameCreateRelativeRotation(rotation)))
	check(flight.SetSurfaceReferenceFrame(ctx, surface))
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
