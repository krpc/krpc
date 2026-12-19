package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/stdlib"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	flight := must(vessel.Flight(ctx))
	control := must(vessel.Control(ctx))
	targetPitch := 45.0
	// [docs]
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)

	// control.SetPitch(ctx,
	//   clamp(0.05*(targetPitch-flight.Pitch(ctx)), -1, 1))
	pitch := must(e.Call(ctx, flight.PitchCall()))
	pitchError := must(e.Subtract(ctx,
		must(e.ConstantDouble(ctx, targetPitch)), pitch))
	command := must(e.CallWithArguments(ctx,
		stdlib.ClampCallTemplate(),
		map[int32]krpc.Expression{
			0: must(e.Multiply(ctx,
				must(e.ConstantDouble(ctx, 0.05)), pitchError)),
			1: must(e.ConstantDouble(ctx, -1)),
			2: must(e.ConstantDouble(ctx, 1)),
		}))
	step := must(e.CallWithArguments(ctx,
		spacecenter.ControlSetPitchCallTemplate(),
		map[int32]krpc.Expression{
			0: must(e.ConstantObject(ctx, control.ID())),
			1: must(e.Cast(ctx, command, must(t.Float(ctx)))),
		}))
	check(krpc.Compile(ctx, step))

	for {
		must(krpc.Run[struct{}](ctx, step))
	}
	// [/docs]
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
