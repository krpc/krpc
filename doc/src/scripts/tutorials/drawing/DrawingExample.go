package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/drawing"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/stdlib"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Drawing Example",
	}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	d := drawing.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	bodies := must(sc.Bodies(ctx))
	kerbin := bodies["Kerbin"]
	kerbinFrame := must(kerbin.ReferenceFrame(ctx))

	// Draw a circular orbit 250 km above Kerbin, as a dashed green path
	// with a label
	radius := must(kerbin.EquatorialRadius(ctx))
	ut := must(sc.UT(ctx))
	orbit := must(spacecenter.OrbitCreateFromOrbitalElements(
		ctx, conn, kerbin, radius+250000, 0, 0, 0, 0, 0, ut))
	path := must(d.AddOrbit(ctx, orbit))
	check(path.SetColor(ctx, stdlib.ColorRGB{G: 1}))
	check(path.SetDashed(ctx, true))
	check(path.SetLabel(ctx, "Target orbit"))

	// Mark the north pole in the map view, with the game's flag icon
	site := must(kerbin.SurfacePosition(ctx, 90, 0, kerbinFrame))
	must(d.AddMapMarker(ctx, site, kerbinFrame,
		drawing.WithIcon(drawing.MapMarkerIconFlag),
		drawing.WithCaption("North pole")))

	// Draw a yellow arrow from the vessel, pointing prograde
	orbitalFrame := must(vessel.OrbitalReferenceFrame(ctx))
	prograde := [3]float64{0, 1, 0}
	arrow := must(d.AddDirectionFromCom(ctx, prograde, orbitalFrame,
		drawing.WithLength(10)))
	check(arrow.SetColor(ctx, stdlib.ColorRGB{R: 1, G: 1}))
	check(arrow.SetEndArrow(ctx, true))

	// Label the arrow with the orbital speed of the vessel
	vesselOrbit := must(vessel.Orbit(ctx))
	for {
		speed := must(vesselOrbit.Speed(ctx))
		check(arrow.SetLabel(ctx, fmt.Sprintf("%.0f m/s", speed)))
		time.Sleep(time.Second)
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
