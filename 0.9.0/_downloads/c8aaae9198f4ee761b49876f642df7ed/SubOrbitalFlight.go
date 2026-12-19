package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(
		ctx, krpc.Options{Name: "Sub-orbital flight"}))
	defer conn.Close()

	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	autoPilot := must(vessel.AutoPilot(ctx))
	control := must(vessel.Control(ctx))

	check(autoPilot.TargetPitchAndHeading(ctx, 90, 90))
	check(autoPilot.SetEngaged(ctx, true))
	check(control.SetThrottle(ctx, 0.5))
	time.Sleep(time.Second)

	fmt.Println("Launch!")
	must(control.ActivateNextStage(ctx))

	e := krpc.BindExpression(conn)

	flight := must(vessel.Flight(ctx))
	{
		meanAltitude := must(e.Call(ctx,
			flight.MeanAltitudeCall()))
		expr := must(e.GreaterThan(ctx,
			meanAltitude, must(e.ConstantDouble(ctx, 500))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}

	fmt.Println("Pitching over")
	check(autoPilot.SetTargetSmoothingTime(ctx, 10))
	check(autoPilot.TargetPitchAndHeading(ctx, 70, 90))

	{
		resources := must(vessel.Resources(ctx))
		liquidFuel := must(e.Call(ctx,
			resources.AmountCall("LiquidFuel")))
		expr := must(e.LessThan(ctx,
			liquidFuel, must(e.ConstantFloat(ctx, 0.1))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}

	fmt.Println("Flame out")
	check(control.SetThrottle(ctx, 0))
	check(autoPilot.SetReferenceFrame(ctx,
		must(vessel.SurfaceVelocityReferenceFrame(ctx))))
	check(autoPilot.SetTargetDirection(ctx, [3]float64{0, 1, 0}))

	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	bodyFlight := must(vessel.Flight(ctx, spacecenter.WithReferenceFrame(
		must(body.ReferenceFrame(ctx)))))
	{
		verticalSpeed := must(e.Call(ctx,
			bodyFlight.VerticalSpeedCall()))
		expr := must(e.LessThan(ctx,
			verticalSpeed, must(e.ConstantDouble(ctx, 0))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}

	fmt.Println("Apoapsis reached, separating")
	must(control.ActivateNextStage(ctx))
	check(autoPilot.SetTargetDirection(ctx, [3]float64{0, -1, 0}))
	check(autoPilot.Wait(ctx))
	check(autoPilot.SetEngaged(ctx, false))

	{
		surfaceAltitude := must(e.Call(ctx,
			flight.SurfaceAltitudeCall()))
		expr := must(e.LessThan(ctx,
			surfaceAltitude, must(e.ConstantDouble(ctx, 2000))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}

	fmt.Println("Deploying the parachute")
	parachutes := must(must(vessel.Parts(ctx)).Parachutes(ctx))
	check(parachutes[0].SetDeployAltitude(ctx, 550))
	must(control.ActivateNextStage(ctx))

	for {
		situation := must(vessel.Situation(ctx))
		if situation == spacecenter.VesselSituationLanded ||
			situation == spacecenter.VesselSituationSplashed {
			break
		}
		fmt.Printf("Altitude = %.1f meters\n",
			must(flight.SurfaceAltitude(ctx)))
		time.Sleep(time.Second)
	}
	fmt.Println("Landed!")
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
