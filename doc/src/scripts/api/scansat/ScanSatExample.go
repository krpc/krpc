package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/scansat"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "SCANsat Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ss := scansat.New(conn)

	scanners := must(ss.Scanners(ctx, vessel))
	for _, scanner := range scanners {
		check(scanner.SetActive(ctx, true))
	}

	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	name := must(body.Name(ctx))
	coverage := must(ss.Coverage(ctx, body, scansat.ScanTypeAltimetry))
	fmt.Printf("Altimetry coverage of %s: %.1f%%\n", name, coverage*100)

	flight := must(vessel.Flight(ctx))
	latitude := must(flight.Latitude(ctx))
	longitude := must(flight.Longitude(ctx))
	elevation := must(ss.Elevation(ctx, body, latitude, longitude))
	if elevation == nil {
		fmt.Println("The terrain below the vessel is not scanned")
	} else {
		fmt.Printf("The terrain below the vessel is at %.0f m\n",
			*elevation)
	}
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
