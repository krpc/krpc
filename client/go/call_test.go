package krpc

import "testing"

func TestLaterOptionWins(t *testing.T) {
	call, err := procedureCall("Test", "Method", []Argument{
		Arg(0, Sint32, 1),
		Arg(1, Sint32, 2),
		Arg(1, Sint32, 3),
	})
	if err != nil {
		t.Fatal(err)
	}
	if len(call.Arguments) != 2 {
		t.Fatalf("%d arguments, want 2", len(call.Arguments))
	}
	if v, _ := Sint32.Decode(nil, call.Arguments[1].Value); v != 3 {
		t.Errorf("argument 1 = %d, want 3", v)
	}
}
