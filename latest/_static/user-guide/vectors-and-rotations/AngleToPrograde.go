package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/stdlib"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	stdLib := stdlib.New(conn)
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	frame := must(body.NonRotatingReferenceFrame(ctx))
	// [docs]
	direction := must(vessel.Direction(ctx, frame))
	flight := must(vessel.Flight(
		ctx, spacecenter.WithReferenceFrame(frame)))
	prograde := must(flight.Prograde(ctx))
	angle := must(stdLib.VectorAngle(ctx, direction, prograde))
	degrees := must(stdLib.RadiansToDegrees(ctx, angle))
	fmt.Println(degrees)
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
