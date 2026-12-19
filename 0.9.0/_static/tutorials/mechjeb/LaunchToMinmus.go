package main

import (
	"context"
	"fmt"
	"log"
	"strings"
	"unicode"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/mechjeb"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

// Wait until the condition is true
func waitFor(ctx context.Context, condition krpc.Expression) {
	event := must(krpc.AddEvent(ctx, condition))
	defer event.Close()
	check(event.Wait(ctx))
}

// Print each step of the autopilot, from a stream of its status
func printSteps(
	ctx context.Context, status krpc.Call[string],
) *krpc.Stream[string] {
	stream := must(krpc.AddStream(ctx, status))
	go func() {
		last := ""
		for update := range stream.Updates() {
			if update.Err != nil {
				return
			}
			// The step, without the figures that change on each update
			line, _, _ := strings.Cut(update.Value, "\n")
			if i := strings.IndexFunc(line, func(r rune) bool {
				return unicode.IsDigit(r) || r == '∞'
			}); i >= 0 {
				line = line[:i]
			}
			step := strings.TrimRight(line, " :=")
			if step != "" && step != last {
				last = step
				fmt.Println(step)
			}
		}
	}()
	return stream
}

// Execute the vessel's maneuver nodes, and wait for the burns
func executeNodes(ctx context.Context, planner mechjeb.ManeuverPlanner) {
	check(planner.ExecuteAllNodes(ctx))
	e := krpc.BindExpression(planner.Connection())
	waitFor(ctx, must(e.Not(ctx, must(e.Call(ctx,
		planner.ExecutingNodeCall())))))
}

func printOrbit(ctx context.Context, vessel spacecenter.Vessel) {
	orbit := must(vessel.Orbit(ctx))
	fmt.Printf("Orbit of %s, %.0f km by %.0f km\n",
		must(must(orbit.Body(ctx)).Name(ctx)),
		must(orbit.ApoapsisAltitude(ctx))/1000,
		must(orbit.PeriapsisAltitude(ctx))/1000)
}

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Launch to Minmus",
	}))
	defer conn.Close()
	sc := spacecenter.New(conn)
	vessel := must(sc.ActiveVessel(ctx))
	mj := mechjeb.New(conn)
	e := krpc.BindExpression(conn)

	// The target orbit, set as in the Ascent Guidance window
	ascent := must(mj.AscentGuidance(ctx))
	check(ascent.SetAscentType(ctx, mechjeb.AscentTypeClassic))
	check(ascent.SetDesiredOrbitAltitude(ctx, 100000))
	check(ascent.SetDesiredInclination(ctx, 0))

	// The Ascent Settings window
	settings := must(ascent.Settings(ctx))
	check(settings.SetAutostage(ctx, true))
	check(settings.SetLimitAngleOfAttack(ctx, true))
	check(settings.SetMaxAngleOfAttack(ctx, 5))
	check(settings.SetAutowarp(ctx, true))

	// Print each step of the autopilot
	status := printSteps(ctx, ascent.StatusCall())

	check(ascent.SetEnabled(ctx, true))
	control := must(vessel.Control(ctx))
	must(control.ActivateNextStage(ctx))

	// Wait for the autopilot to disengage, once the orbit is circular
	waitFor(ctx, must(e.Not(ctx, must(e.Call(ctx,
		ascent.EnabledCall())))))
	check(status.Close())
	printOrbit(ctx, vessel)

	planner := must(mj.ManeuverPlanner(ctx))
	check(planner.SetAutowarp(ctx, true))

	// Stage once a stage burns out, during the burns too
	staging := must(must(mj.Utilities(ctx)).Staging(ctx))
	check(staging.SetEnabled(ctx, true))

	// Target Minmus, and wait for MechJeb to see the target
	minmus := must(sc.Bodies(ctx))["Minmus"]
	check(sc.SetTargetBody(ctx, minmus))
	targetController := must(mj.TargetController(ctx))
	waitFor(ctx, must(e.Call(ctx,
		targetController.NormalTargetExistsCall())))

	// Match planes with Minmus, at the nearest relative node
	plane := must(planner.OperationPlane(ctx))
	check(must(plane.TimeSelector(ctx)).SetTimeReference(
		ctx, mechjeb.TimeReferenceRelNearestAd))
	must(plane.MakeNodes(ctx))
	executeNodes(ctx, planner)

	// The Hohmann transfer, to an encounter with no capture burn
	transfer := must(planner.OperationTransfer(ctx))
	check(must(transfer.TimeSelector(ctx)).SetTimeReference(
		ctx, mechjeb.TimeReferenceComputed))
	check(transfer.SetCapture(ctx, false))
	must(transfer.MakeNodes(ctx))
	executeNodes(ctx, planner)

	// Fine tune the encounter, for a periapsis 20 km above Minmus
	correction := must(planner.OperationCourseCorrection(ctx))
	check(correction.SetFinalPeriapsisAltitude(ctx, 20000))
	must(correction.MakeNodes(ctx))
	executeNodes(ctx, planner)

	// Warp into Minmus' sphere of influence
	orbit := must(vessel.Orbit(ctx))
	check(sc.WarpTo(ctx,
		must(sc.UT(ctx))+must(orbit.TimeToSOIChange(ctx))+60))

	// Circularize at the periapsis
	circularize := must(planner.OperationCircularize(ctx))
	check(must(circularize.TimeSelector(ctx)).SetTimeReference(
		ctx, mechjeb.TimeReferencePeriapsis))
	must(circularize.MakeNodes(ctx))
	executeNodes(ctx, planner)

	check(sc.ClearTarget(ctx))
	printOrbit(ctx, vessel)

	// Stage until the next stage would drop the landing legs. This
	// drops the stages below the lander, and activates the lander's
	// engine.
	check(staging.SetEnabled(ctx, false))
	parts := must(vessel.Parts(ctx))
	legs := must(must(parts.Legs(ctx))[0].Part(ctx))
	for must(control.CurrentStage(ctx)) >
		must(legs.DecoupleStage(ctx))+1 {
		must(control.ActivateNextStage(ctx))
	}

	// Limit the lander's thrust, so its lowest throttle leaves it
	// falling
	for _, engine := range must(parts.Engines(ctx)) {
		check(engine.SetThrustLimit(ctx, 0.3))
	}

	// Land on Minmus' Great Flats, and wait for MechJeb to see the
	// target
	landing := must(mj.LandingGuidance(ctx))
	check(landing.SetTarget(ctx, minmus, 0, -6))
	waitFor(ctx, must(e.Call(ctx,
		targetController.PositionTargetExistsCall())))

	// The settings of the Landing Guidance window
	check(landing.SetTouchdownSpeed(ctx, 1))
	check(landing.SetDeployGears(ctx, true))
	check(landing.SetAutowarp(ctx, true))

	// Print each step of the autopilot
	status = printSteps(ctx, landing.StatusCall())

	check(landing.LandAtTarget(ctx))

	// Wait for the autopilot to disengage, once the vessel has landed
	waitFor(ctx, must(e.Not(ctx, must(e.Call(ctx,
		landing.EnabledCall())))))
	check(status.Close())

	check(sc.ClearTarget(ctx))
	flight := must(vessel.Flight(ctx))
	fmt.Printf("Landed at latitude %.2f, longitude %.2f\n",
		must(flight.Latitude(ctx)), must(flight.Longitude(ctx)))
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
