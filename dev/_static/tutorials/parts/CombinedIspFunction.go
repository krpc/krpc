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
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	// [docs]
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)
	engine := must(e.Parameter(ctx, "engine",
		must(t.ClassType(ctx, "SpaceCenter", "Engine"))))
	params := []krpc.Expression{engine}
	args := map[int32]krpc.Expression{0: engine}

	// The engine's properties, each called on the parameter
	active := must(e.CallWithArguments(
		ctx, spacecenter.EngineActiveCallTemplate(), args))
	hasFuel := must(e.CallWithArguments(
		ctx, spacecenter.EngineHasFuelCallTemplate(), args))
	thrust := must(e.CallWithArguments(
		ctx, spacecenter.EngineAvailableThrustCallTemplate(), args))
	isp := must(e.CallWithArguments(
		ctx, spacecenter.EngineSpecificImpulseCallTemplate(), args))

	// The active engines with fuel
	fueled := must(e.Lambda(ctx, params,
		must(e.ConditionalAnd(ctx, active, hasFuel))))
	engines := must(e.Where(ctx, must(e.Call(ctx,
		parts.EnginesCall())), fueled))

	totalThrust := must(e.Sum(ctx, must(e.Select(ctx,
		engines, must(e.Lambda(ctx, params, thrust))))))
	fuelConsumption := must(e.Sum(ctx, must(e.Select(ctx,
		engines, must(e.Lambda(ctx, params,
			must(e.Divide(ctx, thrust, isp))))))))

	combinedIsp := must(krpc.Run[float32](ctx,
		must(e.Divide(ctx, totalThrust, fuelConsumption))))
	// [/docs]
	fmt.Printf("Combined Isp = %.0f seconds\n", combinedIsp)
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
