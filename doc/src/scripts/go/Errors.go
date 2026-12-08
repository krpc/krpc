package main

import (
	"context"
	"errors"
	"fmt"
	"log"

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
	err = spacecenter.New(conn).Load(ctx, "missing")
	var argErr *krpc.ArgumentError
	if errors.As(err, &argErr) {
		fmt.Println("Failed to load the save:", argErr.Description)
	} else if err != nil {
		log.Fatal(err)
	}
}
