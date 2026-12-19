package main

import (
	"context"
	"fmt"
	"log"
	"math"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{Name: "Launch into orbit"}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	control := must(vessel.Control(ctx))
	autoPilot := must(vessel.AutoPilot(ctx))
	orbit := must(vessel.Orbit(ctx))

	turnStartAltitude := 250.0
	turnEndAltitude := 45000.0
	targetAltitude := 150000.0

	// Set up streams for telemetry
	ut := must(krpc.AddStream(ctx, sc.UTCall()))
	flight := must(vessel.Flight(ctx))
	altitude := must(krpc.AddStream(ctx, flight.MeanAltitudeCall()))
	apoapsis := must(krpc.AddStream(ctx, orbit.ApoapsisAltitudeCall()))
	stage5Resources := must(must(vessel.DecoupleStageAt(ctx, 5)).Resources(
		ctx, spacecenter.WithCumulative(false)))
	stage3Resources := must(must(vessel.DecoupleStageAt(ctx, 3)).Resources(
		ctx, spacecenter.WithCumulative(false)))

	// Pre-launch setup
	check(control.SetSAS(ctx, false))
	check(control.SetRCS(ctx, false))
	check(control.SetThrottle(ctx, 1))

	// Activate the first stage
	check(autoPilot.SetEngaged(ctx, true))
	check(autoPilot.TargetPitchAndHeading(ctx, 90, 90))
	must(control.ActivateNextStage(ctx))

	// Separate each stage when it runs out of fuel
	e := krpc.BindExpression(conn)
	separateWhenEmpty := func(
		resources spacecenter.Resources, fuel string, name string) {
		amount := must(e.Call(ctx,
			resources.AmountCall(fuel)))
		event := must(krpc.AddEvent(ctx, must(e.LessThan(ctx,
			amount, must(e.ConstantFloat(ctx, 0.1))))))
		go func() {
			check(event.Wait(ctx))
			check(event.Close())
			must(control.ActivateNextStage(ctx))
			must(control.ActivateNextStage(ctx))
			fmt.Println(name, "stage separated")
		}()
	}
	separateWhenEmpty(stage5Resources, "SolidFuel", "First")
	separateWhenEmpty(stage3Resources, "LiquidFuel", "Second")

	// Main ascent loop
	for {
		// Gravity turn
		alt := must(altitude.Get(ctx))
		if alt > turnStartAltitude && alt < turnEndAltitude {
			frac := (alt - turnStartAltitude) /
				(turnEndAltitude - turnStartAltitude)
			turnAngle := frac * 90
			check(autoPilot.TargetPitchAndHeading(
				ctx, float32(90-turnAngle), 90))
		}

		// Stop the ascent near the target apoapsis
		if must(apoapsis.Get(ctx)) > targetAltitude*0.9 {
			fmt.Println("Approaching target apoapsis")
			break
		}

		time.Sleep(50 * time.Millisecond)
	}

	// Fine tune the apoapsis at 25% thrust
	check(control.SetThrottle(ctx, 0.25))
	{
		apoapsisAltitude := must(e.Call(ctx,
			orbit.ApoapsisAltitudeCall()))
		expr := must(e.GreaterThanOrEqual(ctx, apoapsisAltitude,
			must(e.ConstantDouble(ctx, targetAltitude))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}
	fmt.Println("Target apoapsis reached")
	check(control.SetThrottle(ctx, 0))

	// Wait until out of atmosphere
	fmt.Println("Coasting out of atmosphere")
	{
		meanAltitude := must(e.Call(ctx,
			flight.MeanAltitudeCall()))
		expr := must(e.GreaterThanOrEqual(ctx,
			meanAltitude, must(e.ConstantDouble(ctx, 70500))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}

	// Plan circularization burn (using vis-viva equation)
	fmt.Println("Planning circularization burn")
	body := must(orbit.Body(ctx))
	mu := must(body.GravitationalParameter(ctx))
	r := must(orbit.Apoapsis(ctx))
	a1 := must(orbit.SemiMajorAxis(ctx))
	a2 := r
	v1 := math.Sqrt(mu * ((2.0 / r) - (1.0 / a1)))
	v2 := math.Sqrt(mu * ((2.0 / r) - (1.0 / a2)))
	deltaV := v2 - v1
	node := must(control.AddNode(ctx,
		must(ut.Get(ctx))+must(orbit.TimeToApoapsis(ctx)),
		spacecenter.WithPrograde(float32(deltaV))))

	// Calculate burn time (using rocket equation)
	force := float64(must(vessel.AvailableThrust(ctx)))
	isp := float64(must(vessel.SpecificImpulse(ctx))) * 9.82
	m0 := float64(must(vessel.Mass(ctx)))
	m1 := m0 / math.Exp(deltaV/isp)
	flowRate := force / isp
	burnTime := (m0 - m1) / flowRate

	// Orientate ship along the burn
	fmt.Println("Orientating ship for circularization burn")
	frame := must(body.NonRotatingReferenceFrame(ctx))
	check(autoPilot.SetReferenceFrame(ctx, frame))
	check(autoPilot.SetTargetDirection(ctx, must(node.RemainingBurnVector(
		ctx, spacecenter.WithReferenceFrame(frame)))))
	check(autoPilot.Wait(ctx))

	// Wait until burn
	fmt.Println("Waiting until circularization burn")
	burnUT := must(ut.Get(ctx)) + must(orbit.TimeToApoapsis(ctx)) -
		(burnTime / 2.0)
	leadTime := 5.0
	check(sc.WarpTo(ctx, burnUT-leadTime))

	// Execute burn
	fmt.Println("Ready to execute burn")
	{
		timeToApoapsis := must(e.Call(ctx,
			orbit.TimeToApoapsisCall()))
		expr := must(e.LessThanOrEqual(ctx, timeToApoapsis,
			must(e.ConstantDouble(ctx, burnTime/2.0))))
		event := must(krpc.AddEvent(ctx, expr))
		check(event.Wait(ctx))
	}
	fmt.Println("Executing burn")
	remainingBurn := must(krpc.AddStream(ctx, node.RemainingBurnVectorCall(
		spacecenter.WithReferenceFrame(frame))))
	remainingDeltaV := must(krpc.AddStream(ctx, node.RemainingDeltaVCall()))
	lowestDeltaV := must(remainingDeltaV.Get(ctx))
	for {
		remaining := must(remainingDeltaV.Get(ctx))
		if remaining <= 0.1 {
			break
		}
		// Steer along the remaining burn, which turns as the vessel
		// moves around its orbit
		check(autoPilot.SetTargetDirection(ctx,
			must(remainingBurn.Get(ctx))))
		// Full throttle, then throttle down for the last few m/s
		throttle := float32(1)
		if remaining <= 5 {
			throttle = 0.05
		}
		check(control.SetThrottle(ctx, throttle))
		// Stop if the burn overshoots, as the remaining delta-v then
		// grows
		if remaining > lowestDeltaV+0.1 {
			break
		}
		lowestDeltaV = math.Min(lowestDeltaV, remaining)
		time.Sleep(50 * time.Millisecond)
	}
	check(control.SetThrottle(ctx, 0))
	check(node.Remove(ctx))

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
