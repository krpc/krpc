package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Vessel velocity",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	bodyFrame := must(body.ReferenceFrame(ctx))
	surfaceFrame := must(vessel.SurfaceReferenceFrame(ctx))
	refFrame := must(spacecenter.ReferenceFrameCreateHybrid(ctx, conn,
		bodyFrame,
		spacecenter.WithReferenceFrameCreateHybridRotation(
			surfaceFrame),
		spacecenter.WithReferenceFrameCreateHybridVelocity(
			bodyFrame),
		spacecenter.WithReferenceFrameCreateHybridAngularVelocity(
			bodyFrame)))
	for {
		flight := must(vessel.Flight(ctx,
			spacecenter.WithReferenceFrame(refFrame)))
		velocity := must(flight.Velocity(ctx))
		fmt.Printf("Surface velocity = (%.1f, %.1f, %.1f)\n",
			velocity[0], velocity[1], velocity[2])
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
