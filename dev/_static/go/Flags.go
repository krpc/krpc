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

	// Show only probes and ships in map mode
	check(sc.SetMapFilter(ctx,
		spacecenter.MapFilterTypeProbes|spacecenter.MapFilterTypeShips))

	// Check whether map mode shows debris
	filter := must(sc.MapFilter(ctx))
	fmt.Println(filter&spacecenter.MapFilterTypeDebris != 0)

	// Show debris as well
	check(sc.SetMapFilter(ctx, filter|spacecenter.MapFilterTypeDebris))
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
