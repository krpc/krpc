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
	comms := must(vessel.Comms(ctx))
	path := must(comms.ControlPath(ctx))
	siteInfo := path[0].StartCall()
	// [docs]
	e := krpc.BindExpression(conn)
	// The Name field of a structure a call returns
	site := must(e.Call(ctx, siteInfo))
	expr := must(e.GetField(ctx, site, "Name"))
	// [/docs]
	_ = expr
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
