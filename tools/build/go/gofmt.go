// Command gofmt formats Go source as gofmt does. With two arguments, it formats the file
// named by the first into the second, for the generated code. With -check, it reports each
// file given that gofmt would change, and fails if there is one. -max-width=N also reports
// each line wider than N columns, with a tab 4 columns wide, as the documentation renders it.
package main

import (
	"bytes"
	"flag"
	"fmt"
	"go/format"
	"os"
	"strings"
)

// The width of a tab in the documentation's code blocks
const tabWidth = 4

func main() {
	checkOnly := flag.Bool("check", false, "report the files gofmt would change")
	maxWidth := flag.Int("max-width", 0, "with -check, the widest line allowed, or 0 for any")
	flag.Parse()
	if *checkOnly {
		os.Exit(check(flag.Args(), *maxWidth))
	}
	if flag.NArg() != 2 {
		fmt.Fprintln(os.Stderr, "usage: gofmt <input> <output> | gofmt -check [-max-width=N] <file>...")
		os.Exit(2)
	}
	_, out, err := formatFile(flag.Arg(0))
	if err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
	if err := os.WriteFile(flag.Arg(1), out, 0o644); err != nil {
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

// Reports the files whose source is not formatted, and the lines wider than maxWidth when it
// is not zero, and returns the exit code
func check(paths []string, maxWidth int) int {
	code := 0
	for _, path := range paths {
		src, out, err := formatFile(path)
		if err != nil {
			fmt.Fprintln(os.Stderr, err)
			code = 1
			continue
		}
		if !bytes.Equal(src, out) {
			fmt.Fprintf(os.Stderr, "%s is not formatted. Run gofmt -w on it.\n", path)
			code = 1
		}
		if maxWidth == 0 {
			continue
		}
		for i, line := range strings.Split(string(src), "\n") {
			if width := renderedWidth(line); width > maxWidth {
				fmt.Fprintf(os.Stderr, "%s:%d is %d columns wide, over the limit of %d\n", path, i+1, width, maxWidth)
				code = 1
			}
		}
	}
	return code
}

// The width of a line, with each tab reaching the next tab stop
func renderedWidth(line string) int {
	width := 0
	for _, r := range line {
		if r == '\t' {
			width += tabWidth - width%tabWidth
		} else {
			width++
		}
	}
	return width
}
