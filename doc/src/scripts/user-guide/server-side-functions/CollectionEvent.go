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
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)

	// A function taking an engine, returning true if it is out of fuel
	engineType := must(t.ClassType(ctx, "SpaceCenter", "Engine"))
	engine := must(e.Parameter(ctx, "engine", engineType))
	hasFuel := must(e.CallWithArguments(ctx,
		spacecenter.EngineHasFuelCallTemplate(),
		map[int32]krpc.Expression{0: engine}))
	outOfFuel := must(e.Lambda(ctx,
		[]krpc.Expression{engine}, must(e.Not(ctx, hasFuel))))

	// Whether any engine satisfies it
	engines := must(e.Call(ctx, parts.EnginesCall()))
	expr := must(e.Any(ctx, engines, outOfFuel))

	event := must(krpc.AddEvent(ctx, expr))
	check(event.Wait(ctx))
	fmt.Println("An engine has run out of fuel")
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
