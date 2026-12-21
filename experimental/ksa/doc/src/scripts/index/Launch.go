package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksa/ksa"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Launch"}))
	defer conn.Close()
	service := ksa.New(conn)
	vehicle := must(service.LaunchVehicle(ctx, "Rocket", "CCSFS LC-39A"))
	flight := must(vehicle.Flight(ctx))
	autoPilot := must(vehicle.AutoPilot(ctx))
	control := must(vehicle.Control(ctx))
	name := must(vehicle.Name(ctx))

	check(autoPilot.TargetPitchAndHeading(ctx, 90, 90))
	check(autoPilot.Engage(ctx))
	check(control.SetThrottle(ctx, 1))
	must(control.ActivateNextSequence(ctx))
	check(control.SetEngineOn(ctx, true))
	fmt.Println(name, "has launched")

	e := krpc.BindExpression(conn)
	altitude := must(e.Call(ctx, flight.MeanAltitudeCall()))
	above := must(e.GreaterThan(ctx,
		altitude, must(e.ConstantDouble(ctx, 10000))))
	event := must(krpc.AddEvent(ctx, above))
	check(event.Wait(ctx))

	check(control.SetEngineOn(ctx, false))
	check(autoPilot.Disengage(ctx))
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
