package main

import (
	"context"
	"fmt"
	"log"
	"math"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/drawing"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/stdlib"
)

type vector = [3]float64

func clamp(x float64) float32 {
	return float32(math.Max(-1, math.Min(1, x)))
}

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Docking"}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	draw := drawing.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	controlling := must(parts.Controlling(ctx))
	port := must(controlling.DockingPort(ctx))
	target := must(sc.TargetDockingPort(ctx))
	frame := must(target.ReferenceFrame(ctx))
	control := must(vessel.Control(ctx))
	autoPilot := must(vessel.AutoPilot(ctx))

	// Turn to face the target port
	fmt.Println("Turning to face the target")
	check(control.SetSAS(ctx, false))
	check(control.SetRCS(ctx, true))
	check(autoPilot.SetReferenceFrame(ctx, frame))
	check(autoPilot.SetTargetDirection(ctx, vector{0, -1, 0}))
	check(autoPilot.SetEngaged(ctx, true))
	check(autoPilot.Wait(ctx))

	// Draw the docking axis, and a line from our port to the target
	axis := must(draw.AddLine(ctx, vector{}, vector{0, 50, 0}, frame))
	check(axis.SetColor(ctx, stdlib.ColorRGB{R: 0, G: 1, B: 0}))
	approach := must(draw.AddLine(ctx, vector{}, vector{}, frame))
	check(approach.SetColor(ctx, stdlib.ColorRGB{R: 1, G: 1, B: 0}))

	// Approach the target port along its axis
	fmt.Println("Approaching")
	position := must(krpc.AddStream(ctx, port.PositionCall(frame)))
	velocity := must(krpc.AddStream(ctx, vessel.VelocityCall(frame)))
	vesselFrame := must(vessel.ReferenceFrame(ctx))
	for {
		state := must(port.State(ctx))
		if state == spacecenter.DockingPortStateDocking ||
			state == spacecenter.DockingPortStateDocked {
			break
		}
		p := must(position.Get(ctx))
		check(approach.SetStart(ctx, p))
		x, y, z := p[0], p[1], p[2]

		// Line up on the axis, then close in along it
		offAxis := math.Hypot(x, z)
		goalY := 0.0
		if offAxis >= 0.5 {
			goalY = math.Max(y, 5)
		}
		ex, ey, ez := -x, goalY-y, -z
		distance := math.Sqrt(ex*ex + ey*ey + ez*ez)
		speed := math.Min(1, math.Max(0.1, 0.2*distance))
		scale := speed / math.Max(distance, 0.01)

		// Thrust towards the velocity we want, in the vessel's
		// frame
		v := must(velocity.Get(ctx))
		thrust := vector{
			2 * (ex*scale - v[0]),
			2 * (ey*scale - v[1]),
			2 * (ez*scale - v[2]),
		}
		t := must(sc.TransformDirection(
			ctx, thrust, frame, vesselFrame))
		check(control.SetRight(ctx, clamp(t[0])))
		check(control.SetForward(ctx, clamp(t[1])))
		check(control.SetUp(ctx, clamp(-t[2])))
		time.Sleep(50 * time.Millisecond)
	}

	// Stop the thrusters, and remove the drawing
	check(control.SetRight(ctx, 0))
	check(control.SetForward(ctx, 0))
	check(control.SetUp(ctx, 0))
	check(autoPilot.SetEngaged(ctx, false))
	check(draw.Clear(ctx))
	fmt.Println("Docked")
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
