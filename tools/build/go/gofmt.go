// Command gofmt formats Go source as gofmt does. With two arguments, it formats the file
// named by the first into the second, for the generated code. With -check, it reports each
// file given that gofmt would change, and fails if there is one.
package main

import (
	"bytes"
	"fmt"
	"go/format"
	"os"
)

func main() {
	if len(os.Args) > 1 && os.Args[1] == "-check" {
		os.Exit(check(os.Args[2:]))
	}
	if len(os.Args) != 3 {
		fmt.Fprintln(os.Stderr, "usage: gofmt <input> <output> | gofmt -check <file>...")
		os.Exit(2)
	}
	_, out, err := formatFile(os.Args[1])
	if err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
	if err := os.WriteFile(os.Args[2], out, 0o644); err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
}

// The source of a file, and the source formatted
func formatFile(path string) ([]byte, []byte, error) {
	src, err := os.ReadFile(path)
	if err != nil {
		return nil, nil, err
	}
	out, err := format.Source(src)
	if err != nil {
		return nil, nil, fmt.Errorf("%s: %w", path, err)
	}
	return src, out, nil
}

// Reports the files whose source is not formatted, and returns the exit code
func check(paths []string) int {
	code := 0
	for _, path := range paths {
		src, out, err := formatFile(path)
		if err != nil {
			fmt.Fprintln(os.Stderr, err)
			code = 1
		} else if !bytes.Equal(src, out) {
			fmt.Fprintf(os.Stderr, "%s is not formatted. Run gofmt -w on it.\n", path)
			code = 1
		}
	}
	return code
}
