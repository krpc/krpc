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
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	engines := must(parts.Engines(ctx))

	var activeEngines []spacecenter.Engine
	for _, engine := range engines {
		active := must(engine.Active(ctx))
		hasFuel := must(engine.HasFuel(ctx))
		if active && hasFuel {
			activeEngines = append(activeEngines, engine)
		}
	}

	fmt.Println("Active engines:")
	for _, engine := range activeEngines {
		part := must(engine.Part(ctx))
		title := must(part.Title(ctx))
		stage := must(part.Stage(ctx))
		fmt.Println("   "+title, "in stage", stage)
	}

	var thrust, fuelConsumption float64
	for _, engine := range activeEngines {
		available := must(engine.AvailableThrust(ctx))
		isp := must(engine.SpecificImpulse(ctx))
		thrust += float64(available)
		fuelConsumption += float64(available / isp)
	}
	isp := thrust / fuelConsumption
	fmt.Printf("Combined Isp = %.0f seconds\n", isp)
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
