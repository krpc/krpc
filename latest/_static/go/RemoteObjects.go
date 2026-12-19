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
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	flightInfo := must(vessel.Flight(ctx))

	// Each read gets the current altitude from the game
	for range 2 {
		altitude := must(flightInfo.MeanAltitude(ctx))
		fmt.Println(altitude)
		time.Sleep(time.Second)
	}

	// Two objects for the same vessel are equal
	same := must(sc.ActiveVessel(ctx))
	fmt.Println(vessel == same)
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
