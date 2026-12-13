package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/mechjeb"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "MechJeb Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ascent := must(mechjeb.New(conn).AscentGuidance(ctx))
	settings := must(ascent.Settings(ctx))

	check(ascent.SetDesiredOrbitAltitude(ctx, 100000))
	check(ascent.SetDesiredInclination(ctx, 6))
	check(settings.SetAutostage(ctx, true))
	check(ascent.SetEnabled(ctx, true))

	control := must(vessel.Control(ctx))
	must(control.ActivateNextStage(ctx))

	// The ascent guidance disables itself once the vessel is in orbit
	for {
		enabled := must(ascent.Enabled(ctx))
		if !enabled {
			break
		}
		time.Sleep(time.Second)
	}

	fmt.Println("Launch complete")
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
