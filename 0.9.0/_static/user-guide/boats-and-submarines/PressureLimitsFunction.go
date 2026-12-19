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
	partType := must(t.ClassType(ctx, "SpaceCenter", "Part"))
	part := must(e.Parameter(ctx, "part", partType))
	params := []krpc.Expression{part}

	// The part's properties, each called on the parameter
	args := map[int32]krpc.Expression{0: part}
	static := must(e.CallWithArguments(
		ctx, spacecenter.PartStaticPressureCallTemplate(), args))
	dynamic := must(e.CallWithArguments(
		ctx, spacecenter.PartDynamicPressureCallTemplate(), args))
	limit := must(e.CallWithArguments(
		ctx, spacecenter.PartMaxPressureCallTemplate(), args))
	title := must(e.CallWithArguments(
		ctx, spacecenter.PartTitleCallTemplate(), args))

	over := must(e.GreaterThan(ctx,
		must(e.Add(ctx, static, dynamic)), limit))
	all := must(e.Call(ctx, parts.AllCall()))
	titles := must(e.Select(ctx,
		must(e.Where(ctx, all, must(e.Lambda(ctx, params, over)))),
		must(e.Lambda(ctx, params, title))))
	overLimit := must(krpc.Run[[]string](ctx, must(e.ToList(ctx, titles))))
	// [/docs]
	for _, name := range overLimit {
		fmt.Println(name)
	}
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
