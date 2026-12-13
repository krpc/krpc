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
	frame := must(body.ReferenceFrame(ctx))
	flight := must(vessel.Flight(
		ctx, spacecenter.WithReferenceFrame(frame)))
	// [docs]
	// Get the remote procedure calls,
	// so they can be passed to the server
	altitudeCall := flight.MeanAltitudeCall()
	speedCall := flight.SpeedCall()

	// Build a function that reads the altitude and the speed
	e := krpc.BindExpression(conn)
	altitude := must(e.Call(ctx, altitudeCall))
	speed := must(e.Call(ctx, speedCall))
	both := must(e.CreateTuple(ctx, []krpc.Expression{altitude, speed}))

	// Run once, so both values come from the same physics tick
	result := must(krpc.Run[[2]float64](ctx, both))
	fmt.Printf("Altitude: %.1f m, speed: %.1f m/s\n",
		result[0], result[1])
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
