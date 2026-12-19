package main

import (
	"context"
	"fmt"
	"log"
	"strings"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	root := must(parts.Root(ctx))
	type entry struct {
		part  spacecenter.Part
		depth int
	}
	stack := []entry{{root, 0}}
	for len(stack) > 0 {
		item := stack[len(stack)-1]
		stack = stack[:len(stack)-1]
		prefix := strings.Repeat(" ", item.depth)
		title := must(item.part.Title(ctx))
		axial := must(item.part.AxiallyAttached(ctx))
		attachMode := "radial"
		if axial {
			attachMode = "axial"
		}
		fmt.Println(prefix + title + " - " + attachMode)
		children := must(item.part.Children(ctx))
		for _, child := range children {
			stack = append(stack, entry{child, item.depth + 1})
		}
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
