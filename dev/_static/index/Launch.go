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
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Launch"}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	flight := must(vessel.Flight(ctx))
	autoPilot := must(vessel.AutoPilot(ctx))
	control := must(vessel.Control(ctx))
	name := must(vessel.Name(ctx))

	check(autoPilot.TargetPitchAndHeading(ctx, 90, 90))
	check(autoPilot.SetEngaged(ctx, true))
	check(control.SetThrottle(ctx, 1))
	must(control.ActivateNextStage(ctx))
	fmt.Println(name, "has launched")

	e := krpc.BindExpression(conn)
	altitude := must(e.Call(ctx,
		flight.MeanAltitudeCall()))
	above := must(e.GreaterThan(ctx,
		altitude, must(e.ConstantDouble(ctx, 10000))))
	event := must(krpc.AddEvent(ctx, above))
	check(event.Wait(ctx))

	check(control.SetThrottle(ctx, 0))
	check(autoPilot.SetEngaged(ctx, false))
	fmt.Println(name, "reached 10 km")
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
