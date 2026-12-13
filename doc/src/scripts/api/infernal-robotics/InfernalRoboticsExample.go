package main

import (
	"context"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/infernalrobotics"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "InfernalRobotics Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ir := infernalrobotics.New(conn)

	group := must(ir.ServoGroupWithName(ctx, vessel, "MyGroup"))
	if group.IsNull() {
		fmt.Println("Group not found")
		return
	}

	servos := must(group.Servos(ctx))
	for _, servo := range servos {
		name := must(servo.Name(ctx))
		position := must(servo.Position(ctx))
		fmt.Println(name, position)
	}

	check(group.MoveRight(ctx))
	time.Sleep(time.Second)
	check(group.Stop(ctx))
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
