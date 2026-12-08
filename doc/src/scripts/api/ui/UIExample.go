package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/ui"
	"github.com/krpc/krpc-go/stdlib"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "User Interface Example",
	}))
	defer conn.Close()
	check(ui.New(conn).Message(ctx, "Hello, World!",
		ui.WithDuration(10),
		ui.WithPosition(ui.MessagePositionTopCenter),
		ui.WithColor(stdlib.ColorRGBA{
			R: 1, G: 0.92, B: 0.016, A: 1}),
		ui.WithSize(20)))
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
