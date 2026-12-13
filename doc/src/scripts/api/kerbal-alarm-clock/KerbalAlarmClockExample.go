package main

import (
	"context"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/kerbalalarmclock"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{
		Name: "Kerbal Alarm Clock Example",
	}))
	defer conn.Close()
	ut := must(spacecenter.New(conn).UT(ctx))
	alarm := must(kerbalalarmclock.New(conn).CreateAlarm(ctx,
		kerbalalarmclock.AlarmTypeRaw, "My New Alarm", ut+10))
	check(alarm.SetNotes(ctx,
		"10 seconds have now passed since the alarm was created."))
	check(alarm.SetAction(ctx, kerbalalarmclock.AlarmActionMessageOnly))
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
