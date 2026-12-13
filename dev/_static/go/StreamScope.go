package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

// Prints the altitude ten times, from a stream the function removes as it
// returns
func printAltitude(ctx context.Context, flight spacecenter.Flight) error {
	altitude, err := krpc.AddStream(ctx, flight.MeanAltitudeCall())
	if err != nil {
		return err
	}
	defer altitude.Close()
	for range 10 {
		value, err := altitude.Get(ctx)
		if err != nil {
			return err
		}
		fmt.Println(value)
	}
	return nil
}

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	flight := must(vessel.Flight(ctx))
	check(printAltitude(ctx, flight))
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
