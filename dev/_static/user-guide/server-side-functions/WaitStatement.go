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
	meanAltitude := flight.MeanAltitudeCall()
	// [docs]
	e := krpc.BindExpression(conn)
	// Wait until the vessel climbs past 1000 m, then read its altitude
	altitude := must(e.Call(ctx, meanAltitude))
	above := must(e.GreaterThan(ctx,
		altitude, must(e.ConstantDouble(ctx, 1000))))
	expr := must(e.Block(ctx, []krpc.Expression{
		must(e.WaitUntil(ctx, above, must(e.ConstantInt(ctx, 0)))),
		altitude,
	}))
	fmt.Println(must(krpc.Run[float64](ctx, expr)))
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
