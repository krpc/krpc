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
	// [docs]
	parts := must(vessel.Parts(ctx))
	all := must(parts.All(ctx))
	for _, part := range all {
		static := must(part.StaticPressure(ctx))
		dynamic := must(part.DynamicPressure(ctx))
		limit := must(part.MaxPressure(ctx))
		if float64(static+dynamic) > limit {
			title := must(part.Title(ctx))
			fmt.Println(title, "is over its pressure limit")
		}
	}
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
