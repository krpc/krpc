package main

import (
	"context"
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
	t := krpc.BindType(conn)
	// Truncate the altitude to a whole number of meters
	altitude := must(e.Call(ctx, meanAltitude))
	intType := must(t.Int(ctx))
	expr := must(e.Cast(ctx, altitude, intType))
	// [/docs]
	_ = expr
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
