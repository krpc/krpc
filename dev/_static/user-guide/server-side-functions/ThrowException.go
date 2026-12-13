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
	resources := must(vessel.Resources(ctx))
	// [docs]
	e := krpc.BindExpression(conn)
	amount := resources.AmountCall("LiquidFuel")
	expr := must(e.IfThen(ctx,
		must(e.LessThan(ctx,
			must(e.Call(ctx, amount)),
			must(e.ConstantDouble(ctx, 100)))),
		must(e.Throw(ctx, "KRPC", "InvalidOperationException",
			must(e.ConstantString(ctx, "not enough fuel"))))))
	must(krpc.Run[struct{}](ctx, expr))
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
