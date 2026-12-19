package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	e := krpc.BindExpression(conn)
	t := krpc.BindType(conn)
	intType := must(t.Int(ctx))

	// total := 0; for _, x := range []int32{1, 2, 3} { total += x }
	total := must(e.Variable(ctx, "total", intType))
	x := must(e.Variable(ctx, "x", intType))
	values := must(e.CreateList(ctx, []krpc.Expression{
		must(e.ConstantInt(ctx, 1)),
		must(e.ConstantInt(ctx, 2)),
		must(e.ConstantInt(ctx, 3)),
	}))
	program := must(e.BlockWithVariables(ctx,
		[]krpc.Expression{total, x},
		[]krpc.Expression{
			must(e.Assign(ctx, total, must(e.ConstantInt(ctx, 0)))),
			must(e.ForEach(ctx, x, values,
				must(e.Assign(ctx, total, must(e.Add(ctx, total, x)))))),
			total,
		}))

	result := must(krpc.Run[int32](ctx, program))
	fmt.Println(result)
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
