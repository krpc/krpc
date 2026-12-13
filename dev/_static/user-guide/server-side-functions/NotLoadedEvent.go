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
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)

	// above = meanAltitude > 1000, or false if the vessel is not loaded
	above := must(e.Variable(ctx, "above", must(t.Bool(ctx))))
	altitude := must(e.Call(ctx,
		flight.MeanAltitudeCall()))
	limit := must(e.ConstantDouble(ctx, 1000))
	tryAbove := must(e.Assign(ctx, above,
		must(e.GreaterThan(ctx, altitude, limit))))
	notAbove := must(e.Assign(ctx, above, must(e.ConstantBool(ctx, false))))
	above1000m := must(e.BlockWithVariables(ctx,
		[]krpc.Expression{above},
		[]krpc.Expression{
			must(e.TryCatch(ctx, tryAbove,
				"KRPC", "ObjectNotLoadedException",
				krpc.Expression{}, notAbove)),
			above,
		}))

	event := must(krpc.AddEvent(ctx, above1000m))
	check(event.Wait(ctx))
	fmt.Println("Altitude reached 1000m")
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
