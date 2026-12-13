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
	// [docs]
	panels := must(parts.SolarPanels(ctx))
	antennas := must(parts.Antennas(ctx))
	var deployables []spacecenter.DeployablePart
	for _, panel := range panels {
		deployables = append(deployables, panel.DeployablePart)
	}
	for _, antenna := range antennas {
		deployables = append(deployables, antenna.DeployablePart)
	}

	for _, deployable := range deployables {
		// Declared by DeployablePart
		deployed := must(deployable.Deployed(ctx))
		fmt.Println(deployed)
		panel, ok := krpc.As[spacecenter.SolarPanel](deployable)
		if ok {
			flow := must(panel.EnergyFlow(ctx))
			fmt.Println(flow)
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
