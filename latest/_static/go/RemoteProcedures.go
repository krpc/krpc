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
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))

	check(vessel.SetName(ctx, "My Vessel"))

	flightInfo := must(vessel.Flight(ctx))
	altitude := must(flightInfo.MeanAltitude(ctx))
	fmt.Println(altitude)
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
