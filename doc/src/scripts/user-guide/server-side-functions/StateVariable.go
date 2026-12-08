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
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	e := krpc.BindExpression(conn)

	// [docs]
	// updates := 0, kept from one evaluation to the next
	updates := must(e.StateVariable(ctx, "updates",
		must(e.ConstantInt(ctx, 0))))
	// if vessel.Thrust() > 0 { updates++ }
	// return updates
	thrust := must(e.Call(ctx,
		vessel.ThrustCall()))
	firing := must(e.GreaterThan(ctx, thrust,
		must(e.ConstantFloat(ctx, 0))))
	increment := must(e.Assign(ctx, updates,
		must(e.Add(ctx, updates, must(e.ConstantInt(ctx, 1))))))
	counter := must(e.Block(ctx, []krpc.Expression{
		must(e.IfThen(ctx, firing, increment)),
		updates,
	}))

	stream := must(krpc.AddFunctionStream[int32](ctx, counter))
	// [/docs]
	for {
		value := must(stream.Get(ctx))
		fmt.Println("Updates with the engines firing:", value)
		time.Sleep(time.Second)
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
