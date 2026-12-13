package main

import (
	"context"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/drawing"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Drawing Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	frame := must(vessel.ReferenceFrame(ctx))
	must(drawing.New(conn).AddDirectionFromCom(ctx,
		[3]float64{0, 1, 0}, frame,
		drawing.WithLength(10)))
	time.Sleep(10 * time.Second)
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
