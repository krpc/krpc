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
	constant := func(value int32) krpc.Expression {
		return must(e.ConstantInt(ctx, value))
	}

	// total := 0
	// for _, x := range []int32{1, 2, 3} {
	//     switch x {
	//     case 1, 2:
	//         total += 10
	//     default:
	//         total += 1
	//     }
	// }
	total := must(e.Variable(ctx, "total", intType))
	x := must(e.Variable(ctx, "x", intType))
	values := must(e.CreateList(ctx, []krpc.Expression{
		constant(1), constant(2), constant(3),
	}))
	body := must(e.Match(ctx, x,
		[][]krpc.Expression{{constant(1), constant(2)}, {}},
		[]krpc.Expression{
			must(e.Assign(ctx, total,
				must(e.Add(ctx, total, constant(10))))),
			must(e.Assign(ctx, total,
				must(e.Add(ctx, total, constant(1))))),
		}))
	program := must(e.BlockWithVariables(ctx,
		[]krpc.Expression{total, x},
		[]krpc.Expression{
			must(e.Assign(ctx, total, constant(0))),
			must(e.ForEach(ctx, x, values, body)),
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
