package main

import (
	"context"
	"log"
	"os"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/dockingcamera"
	"github.com/krpc/krpc-go/ksp/spacecenter"
	"github.com/krpc/krpc-go/stdlib"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Docking Camera Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	cameras := must(parts.WithName(ctx, "OnboardCamera"))
	camera := must(dockingcamera.New(conn).Camera(ctx, cameras[0]))
	image := must(camera.Image(ctx,
		dockingcamera.WithFormat(stdlib.ImageFormatPNG),
		dockingcamera.WithQuality(75)))
	check(os.WriteFile("camera.png", image, 0o644))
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
