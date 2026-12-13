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
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Vessel speed"}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	obtFrame := must(body.NonRotatingReferenceFrame(ctx))
	srfFrame := must(body.ReferenceFrame(ctx))
	for {
		obtFlight := must(vessel.Flight(ctx,
			spacecenter.WithReferenceFrame(obtFrame)))
		obtSpeed := must(obtFlight.Speed(ctx))
		srfFlight := must(vessel.Flight(ctx,
			spacecenter.WithReferenceFrame(srfFrame)))
		srfSpeed := must(srfFlight.Speed(ctx))
		fmt.Printf(
			"Orbital speed = %.1f m/s, "+
				"Surface speed = %.1f m/s\n",
			obtSpeed, srfSpeed)
		time.Sleep(time.Second)
	}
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
