package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/ksp/ui"
	"github.com/krpc/krpc-go/stdlib"
)

type size = [2]float64

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "User Interface Example",
	}))
	defer conn.Close()
	canvas := must(ui.New(conn).StockCanvas(ctx))

	// Get the size of the game window in pixels
	canvasRect := must(canvas.RectTransform(ctx))
	screenSize := must(canvasRect.Size(ctx))

	// Add a panel to contain the UI elements. The user can drag it
	// around the screen with the mouse.
	panel := must(canvas.AddPanel(ctx))
	check(panel.SetDraggable(ctx, true))

	// Position the panel on the left of the screen
	rect := must(panel.RectTransform(ctx))
	check(rect.SetSize(ctx, size{200, 120}))
	check(rect.SetPosition(ctx, size{110 - screenSize[0]/2, 0}))

	// Lay the contents of the panel out in a column
	layout := must(panel.AddVerticalLayout(ctx))
	check(layout.SetPadding(ctx, ui.Padding{
		Left: 10, Right: 10, Top: 10, Bottom: 10}))
	check(layout.SetSpacing(ctx, 6))

	// Add a button to set the throttle to maximum, with a tooltip shown
	// while the mouse rests on it
	button := must(panel.AddButton(ctx, "Full Throttle"))
	check(button.SetTooltip(ctx, "Set the throttle to maximum"))
	buttonLayout := must(button.LayoutElement(ctx))
	check(buttonLayout.SetPreferredSize(ctx, size{-1, 30}))

	// Add a slider to set the throttle by hand
	slider := must(panel.AddSlider(ctx))
	sliderLayout := must(slider.LayoutElement(ctx))
	check(sliderLayout.SetPreferredSize(ctx, size{-1, 20}))

	// Add some text displaying the total engine thrust
	text := must(panel.AddText(ctx, "Thrust: 0 kN"))
	check(text.SetColor(ctx, stdlib.ColorRGBA{R: 1, G: 1, B: 1, A: 1}))
	check(text.SetSize(ctx, 18))

	// Set up streams to monitor the button and the slider
	buttonClicked := must(krpc.AddStream(ctx, button.ClickedCall()))
	sliderChanged := must(krpc.AddStream(ctx, slider.ChangedCall()))

	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	control := must(vessel.Control(ctx))
	for {
		// Handle the throttle button being clicked
		clicked := must(buttonClicked.Get(ctx))
		if clicked {
			check(control.SetThrottle(ctx, 1))
			check(slider.SetValue(ctx, 1))
			check(button.SetClicked(ctx, false))
		}

		// Handle the user moving the throttle slider
		changed := must(sliderChanged.Get(ctx))
		if changed {
			value := must(slider.Value(ctx))
			check(control.SetThrottle(ctx, value))
			check(slider.SetChanged(ctx, false))
		}

		// Update the thrust text
		thrust := must(vessel.Thrust(ctx))
		check(text.SetContent(ctx,
			fmt.Sprintf("Thrust: %.0f kN", thrust/1000)))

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
