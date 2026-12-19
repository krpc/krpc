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
	part := must(parts.Root(ctx))
	temperature := must(krpc.AddStream(ctx, part.TemperatureCall()))
	// [docs]
	for {
		err := temperature.Wait(ctx)
		var destroyed *krpc.ObjectDestroyedError
		if errors.As(err, &destroyed) {
			fmt.Println("The part was destroyed")
			return
		} else if err != nil {
			log.Fatal(err)
		}
		value := must(temperature.Get(ctx))
		fmt.Println("Temperature", value)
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
