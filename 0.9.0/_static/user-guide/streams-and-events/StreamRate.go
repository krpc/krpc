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
	// [docs]
	altitude := must(krpc.AddStream(ctx, flight.MeanAltitudeCall()))
	check(altitude.SetRate(ctx, 10))
	for {
		value := must(altitude.Get(ctx))
		fmt.Println(value)
		time.Sleep(100 * time.Millisecond)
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
