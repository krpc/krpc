package main

import (
	"context"
	"errors"
	"fmt"
	"log"
	"time"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	conn, err := krpc.Connect(context.Background(), krpc.Options{})
	if err != nil {
		log.Fatal(err)
	}
	defer conn.Close()

	// Give up on the call after 100 milliseconds
	ctx, cancel := context.WithTimeout(context.Background(),
		100*time.Millisecond)
	defer cancel()
	vessel, err := spacecenter.New(conn).ActiveVessel(ctx)
	if errors.Is(err, context.DeadlineExceeded) {
		fmt.Println("The call took too long")
		return
	} else if err != nil {
		log.Fatal(err)
	}
	fmt.Println(vessel.ID())
}
