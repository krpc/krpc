package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/kerbalengineerredux"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Kerbal Engineer Redux Example",
	}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	ker := kerbalengineerredux.New(conn)

	stages := must(ker.Stages(ctx, vessel))
	for i := len(stages) - 1; i >= 0; i-- {
		stage := stages[i]
		fmt.Printf("Stage %d: %.0f m/s, TWR %.2f\n",
			stage.Number, stage.DeltaV, stage.AvailableTWR)
	}

	burn := must(ker.BurnTime(ctx, vessel, 500))
	if burn == nil {
		fmt.Println("Not enough delta-v for the burn")
	} else {
		fmt.Printf("A 500 m/s burn takes %.1f seconds\n",
			burn.Duration)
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
