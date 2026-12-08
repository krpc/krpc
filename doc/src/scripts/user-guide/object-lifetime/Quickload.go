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
	// [docs]
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	chutes := must(parts.WithName(ctx, "parachuteSingle"))
	parachute := must(chutes[0].Parachute(ctx))
	check(sc.Quickload(ctx))
	// reads the parachute of the loaded game
	state := must(parachute.State(ctx))
	fmt.Println(int32(state))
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
