package main

import (
	"context"
	"log"
	"time"

	"github.com/krpc/krpc-go"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	k := krpc.New(conn)
	// [docs]
	check(k.SetGameScene(ctx, krpc.GameSceneSpaceCenter))
	for {
		scene := must(k.GameScene(ctx))
		if scene == krpc.GameSceneSpaceCenter {
			break
		}
		time.Sleep(100 * time.Millisecond)
	}
	// [/docs]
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
