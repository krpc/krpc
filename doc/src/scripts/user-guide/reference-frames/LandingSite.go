package main

import (
	"context"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/drawing"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Landing Site"}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	// Define the landing site as the top of the VAB
	landingLatitude := -(0.0 + (5.0 / 60.0) + (48.38 / 60.0 / 60.0))
	landingLongitude := -(74.0 + (37.0 / 60.0) + (12.2 / 60.0 / 60.0))
	landingAltitude := 111.0
	// Determine landing site reference frame
	// (orientation: x=zenith, y=north, z=east)
	landingReferenceFrame := must(body.SurfaceReferenceFrame(ctx,
		landingLatitude, landingLongitude,
		spacecenter.WithAltitude(landingAltitude)))
	// Draw axes
	must(drawing.New(conn).AddAxes(ctx, landingReferenceFrame,
		drawing.WithLength(10)))
	for {
		time.Sleep(time.Second)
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
