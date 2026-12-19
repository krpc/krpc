package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/remotetech"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "RemoteTech Example",
	}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	rt := remotetech.New(conn)
	vessel := must(sc.ActiveVessel(ctx))

	// Set a dish target
	parts := must(vessel.Parts(ctx))
	dishes := must(parts.WithTitle(ctx, "Reflectron KR-7"))
	antenna := must(rt.Antenna(ctx, dishes[0]))
	bodies := must(sc.Bodies(ctx))
	check(antenna.SetTargetBody(ctx, bodies["Jool"]))

	// Get info about the vessels communications
	comms := must(rt.Comms(ctx, vessel))
	delay := must(comms.SignalDelay(ctx))
	fmt.Printf("Signal delay = %.1f seconds\n", delay)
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
