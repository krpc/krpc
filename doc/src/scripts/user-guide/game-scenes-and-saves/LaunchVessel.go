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
	// [docs]
	names := must(sc.LaunchableVessels(ctx, "VAB"))
	for _, name := range names {
		fmt.Println(name)
	}
	check(sc.LaunchVesselFromVAB(ctx, "Kerbal X",
		spacecenter.WithRecover(true)))
	vessel := must(sc.ActiveVessel(ctx))
	name := must(vessel.Name(ctx))
	fmt.Println(name)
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
