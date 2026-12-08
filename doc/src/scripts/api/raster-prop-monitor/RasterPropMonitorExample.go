package main

import (
	"context"
	"log"
	"slices"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/rasterpropmonitor"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Raster Prop Monitor Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))

	// The first screen in the IVA, and the content of its krpc page
	monitors := must(rasterpropmonitor.New(conn).Monitors(ctx, vessel))
	monitor := monitors[0]
	display := must(monitor.Display(ctx))

	// Raster Prop Monitor formats the SAS variable,
	// and keeps it up to date
	check(display.SetText(ctx, "SAS: {ON;OFF;OFF} $&$ SAS"))

	// A press of the NAV button shows the page
	check(monitor.CaptureButton(ctx, "buttonR1", "krpc"))

	// Each press of the ENTER button toggles SAS
	buttons := must(monitor.Buttons(ctx))
	enter := int32(slices.Index(buttons, "button_ENTER"))
	pressed := must(display.ButtonPressed(ctx, enter))
	control := must(vessel.Control(ctx))
	for {
		check(pressed.Wait(ctx))
		sas := must(control.SAS(ctx))
		check(control.SetSAS(ctx, !sas))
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
