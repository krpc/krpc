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
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Space Objects Example",
	}))
	defer conn.Close()
	spaceCenter := spacecenter.New(conn)
	for _, vessel := range must(spaceCenter.SpaceObjects(ctx)) {
		spaceObject := must(vessel.SpaceObject(ctx))
		if !must(spaceObject.Tracked(ctx)) {
			check(spaceObject.StartTracking(ctx))
			fmt.Println("Tracking", must(vessel.Name(ctx)))
		}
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
