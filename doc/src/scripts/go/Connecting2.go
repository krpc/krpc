package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name:    "My Example Program",
		Address: "192.168.1.10:1000",
	}))
	defer conn.Close()
	status := must(krpc.New(conn).GetStatus(ctx))
	fmt.Println(status.Version)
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
