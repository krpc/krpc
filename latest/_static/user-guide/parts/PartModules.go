package main

import (
	"context"
	"fmt"
	"log"

	"github.com/krpc/krpc-go"
	"github.com/krpc/krpc-go/ksp/spacecenter"
)

func main() {
	ctx := context.Background()
	conn := must(krpc.Connect(ctx, krpc.Options{}))
	defer conn.Close()
	vessel := must(spacecenter.New(conn).ActiveVessel(ctx))
	parts := must(vessel.Parts(ctx))
	// [docs]
	// Print the fields the right-click menu shows for each engine
	engines := must(parts.ModulesWithName(ctx, "ModuleEngines"))
	for _, engine := range engines {
		part := must(engine.Part(ctx))
		title := must(part.Title(ctx))
		fields := must(engine.FieldList(ctx))
		for _, field := range fields {
			visible := must(field.Visible(ctx))
			if !visible {
				continue
			}
			name := must(field.GuiName(ctx))
			value := must(field.Value(ctx))
			fmt.Println(title, name, value)
		}
	}

	// Limit the thrust of each engine to half
	for _, engine := range engines {
		fields := must(engine.FieldList(ctx))
		for _, field := range fields {
			name := must(field.Name(ctx))
			if name == "thrustPercentage" {
				check(field.SetFloatValue(ctx, 50))
			}
		}
	}

	// Extend the solar panels, as their Extend button does
	panels := must(parts.ModulesWithName(ctx,
		"ModuleDeployableSolarPanel"))
	for _, panel := range panels {
		events := must(panel.EventList(ctx))
		for _, event := range events {
			name := must(event.Name(ctx))
			active := must(event.Active(ctx))
			if name == "Extend" && active {
				check(event.Trigger(ctx))
			}
		}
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
