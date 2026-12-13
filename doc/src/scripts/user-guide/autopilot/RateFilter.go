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
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	// [docs]
	ap := must(vessel.AutoPilot(ctx))
	// notch a known 1.4 Hz pitch and yaw bending mode from the start
	check(ap.SetPitchYawRateFilterMode(
		ctx, spacecenter.RateFilterModeNotch))
	check(ap.SetPitchYawOscillationFrequency(ctx, 1.4))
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
