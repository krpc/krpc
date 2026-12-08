package main

import (
	"context"
	"fmt"
	"log"
	"math"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Angle of attack",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	orbit := must(vessel.Orbit(ctx))
	body := must(orbit.Body(ctx))
	frame := must(body.ReferenceFrame(ctx))
	for {
		d := must(vessel.Direction(ctx, frame))
		v := must(vessel.Velocity(ctx, frame))
		// Compute the dot product of d and v
		dotProd := d[0]*v[0] + d[1]*v[1] +
			d[2]*v[2]
		// Compute the magnitude of v, as d is a unit vector
		vMag := math.Sqrt(v[0]*v[0] + v[1]*v[1] +
			v[2]*v[2])
		// Compute the angle between the vectors
		angle := 0.0
		if vMag > 0 {
			angle = math.Acos(dotProd/vMag) * (180 / math.Pi)
		}
		fmt.Printf("Angle of attack = %.1f degrees\n", angle)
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
