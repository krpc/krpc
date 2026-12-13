package main

import (
	"context"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/drawing"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

type vector = [3]float64

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Visual Debugging",
	}))
	defer conn.Close()
	d := drawing.New(conn)
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	// Draw the axes of the surface reference frame
	surfaceFrame := must(vessel.SurfaceReferenceFrame(ctx))
	must(d.AddAxes(ctx, surfaceFrame, drawing.WithLength(10)))
	// Draw the direction of the surface velocity, as a labeled arrow
	refFrame := must(vessel.SurfaceVelocityReferenceFrame(ctx))
	line := must(d.AddDirectionFromCom(ctx,
		vector{0, 1, 0},
		refFrame, drawing.WithLength(10)))
	check(line.SetEndArrow(ctx, true))
	check(line.SetLabel(ctx, "Surface velocity"))
	for {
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
