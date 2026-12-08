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
	altitude := must(krpc.AddStream(ctx, flight.MeanAltitudeCall()))
	speed := must(krpc.AddStream(ctx, flight.SpeedCall()))
	// [docs]
	// Print each new value, and a line each second
	ticker := time.NewTicker(time.Second)
	defer ticker.Stop()
	for {
		select {
		case u := <-altitude.Updates():
			if u.Err != nil {
				log.Fatal(u.Err)
			}
			fmt.Println("Altitude", u.Value)
		case u := <-speed.Updates():
			if u.Err != nil {
				log.Fatal(u.Err)
			}
			fmt.Println("Speed", u.Value)
		case <-ticker.C:
			fmt.Println("Still flying")
		}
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
