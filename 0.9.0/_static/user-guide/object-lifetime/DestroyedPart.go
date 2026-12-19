package main

import (
	"context"
	"errors"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	all := must(parts.All(ctx))
	part := all[0]
	// [docs]
	temperature, err := part.Temperature(ctx)
	var destroyed *krpc.ObjectDestroyedError
	if errors.As(err, &destroyed) {
		fmt.Println("that part is gone")
	} else if err != nil {
		log.Fatal(err)
	} else {
		fmt.Println(temperature)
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
