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
	spaceCenter := spacecenter.New(conn)
	vessels := must(spaceCenter.Vessels(ctx))
	someVessel := vessels[0]
	// [docs]
	e := krpc.BindExpression(conn)
	targetCall := spaceCenter.TargetVesselCall()
	target := must(e.Call(ctx, targetCall))
	constant := must(e.ConstantObject(ctx, someVessel.ID()))
	expr := must(e.Equal(ctx, target, constant))
	event := must(krpc.AddEvent(ctx, expr))
	// [/docs]
	_ = event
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
