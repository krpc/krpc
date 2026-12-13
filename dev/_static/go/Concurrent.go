package main

import (
	"context"
	"fmt"
	"log"
	"sync"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn, err := krpc.Connect(ctx, krpc.Options{})
	if err != nil {
		log.Fatal(err)
	}
	defer conn.Close()
	vessel, err := spacecenter.New(conn).ActiveVessel(ctx)
	if err != nil {
		log.Fatal(err)
	}

	// Each goroutine waits for its own response
	var wg sync.WaitGroup
	var name string
	var mass, thrust float32
	var errs [3]error
	wg.Go(func() { name, errs[0] = vessel.Name(ctx) })
	wg.Go(func() { mass, errs[1] = vessel.Mass(ctx) })
	wg.Go(func() { thrust, errs[2] = vessel.Thrust(ctx) })
	wg.Wait()
	for _, err := range errs {
		if err != nil {
			log.Fatal(err)
		}
	}
	fmt.Println(name, mass, thrust)
}
