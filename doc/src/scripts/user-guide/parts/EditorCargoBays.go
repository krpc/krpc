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
	sc := spacecenter.New(conn)
	// [docs]
	editor := must(sc.Editor(ctx))
	vessel := must(editor.Vessel(ctx))
	parts := must(vessel.Parts(ctx))
	for _, bay := range must(parts.CargoBays(ctx)) {
		check(bay.SetOpen(ctx, true))
		part := must(bay.Part(ctx))
		fmt.Println(must(part.Title(ctx)))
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
