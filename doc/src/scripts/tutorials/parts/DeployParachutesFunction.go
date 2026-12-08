package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	// [docs]
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)

	// for _, parachute := range parachutes {
	//     parachute.Deploy(ctx)
	// }
	parachute := must(e.Variable(ctx, "parachute",
		must(t.ClassType(ctx, "SpaceCenter", "Parachute"))))
	deploy := must(e.CallWithArguments(ctx,
		spacecenter.ParachuteDeployCallTemplate(),
		map[int32]krpc.Expression{0: parachute}))
	parachutes := must(e.Call(ctx,
		parts.ParachutesCall()))
	program := must(e.BlockWithVariables(ctx,
		[]krpc.Expression{parachute},
		[]krpc.Expression{
			must(e.ForEach(ctx, parachute, parachutes, deploy)),
		}))

	must(krpc.Run[struct{}](ctx, program))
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
