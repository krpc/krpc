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
	flight := must(vessel.Flight(ctx))
	// [docs]
	altitudeCall := flight.MeanAltitudeCall()
	e := krpc.BindExpression(conn)
	altitude := must(e.Call(ctx, altitudeCall))
	limit := must(e.ConstantDouble(ctx, 10000))
	above := must(e.GreaterThan(ctx, altitude, limit))
	event := must(krpc.AddEvent(ctx, above))
	check(event.Wait(ctx))
	fmt.Println("Above 10 km")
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
