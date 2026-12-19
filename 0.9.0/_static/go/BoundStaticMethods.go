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
	frame := must(vessel.ReferenceFrame(ctx))
	// Bind the static methods to the connection once
	orbit := spacecenter.BindOrbit(conn)
	normal := must(orbit.ReferencePlaneNormal(ctx, frame))
	direction := must(orbit.ReferencePlaneDirection(ctx, frame))
	fmt.Println(normal, direction)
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
