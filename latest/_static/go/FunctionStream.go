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
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	flight := must(vessel.Flight(ctx))
	altitudeCall := flight.MeanAltitudeCall()
	// [docs]
	// Build a function that computes
	// the vessel's altitude in kilometers
	e := krpc.BindExpression(conn)
	altitude := must(e.Call(ctx, altitudeCall))
	thousand := must(e.ConstantDouble(ctx, 1000))
	km := must(e.Divide(ctx, altitude, thousand))

	// Stream the value of the function
	stream := must(krpc.AddFunctionStream[float64](ctx, km))
	for {
		value := must(stream.Get(ctx))
		fmt.Printf("Altitude: %.3f km\n", value)
		time.Sleep(time.Second)
	}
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
