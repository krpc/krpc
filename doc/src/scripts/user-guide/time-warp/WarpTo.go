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
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	// [docs]
	ut := must(sc.UT(ctx))
	orbit := must(vessel.Orbit(ctx))
	timeToApoapsis := must(orbit.TimeToApoapsis(ctx))
	check(sc.WarpTo(ctx, ut+timeToApoapsis-10,
		spacecenter.WithMaxRailsRate(100000),
		spacecenter.WithMaxPhysicsRate(2)))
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
