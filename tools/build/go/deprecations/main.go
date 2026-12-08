// Command deprecations runs staticcheck's deprecation check, SA1019, on a Go source, and prints
// each report as "<file>:<line>:<column>: <message> (SA1019)", for
// tools/build/deprecation_signals.py to record. Usage:
//
//	deprecations -goroot <dir> -pkg <import path>=<file>,... <source>
//
// -pkg gives the files of each package the source imports, other than the standard library's, which
// is read from the sources in -goroot.
package main

import (
	"flag"
	"fmt"
	"go/ast"
	"go/build"
	"go/parser"
	"go/token"
	"go/types"
	"os"
	"path/filepath"
	"strings"

	"golang.org/x/tools/go/analysis"
	"golang.org/x/tools/go/analysis/checker"
	"golang.org/x/tools/go/packages"
	"honnef.co/go/tools/staticcheck/sa1019"
)

// The files of a package, by import path
type packageFiles map[string][]string

func (p packageFiles) String() string { return fmt.Sprint(map[string][]string(p)) }

func (p packageFiles) Set(value string) error {
	path, files, ok := strings.Cut(value, "=")
	if !ok {
		return fmt.Errorf("expected <import path>=<file>,..., got %q", value)
	}
	p[path] = strings.Split(files, ",")
	return nil
}

// Type-checks packages from their sources, with the syntax and type information the analyzers need
type loader struct {
	fset     *token.FileSet
	context  build.Context
	files    packageFiles
	packages map[string]*packages.Package
}

// Loads a package given by -pkg, or else from the standard library, where an import from dir
// can resolve to a package the standard library vendors
func (l *loader) load(path, dir string) (*packages.Package, error) {
	var files []string
	if all, ok := l.files[path]; ok {
		// A package's files include those its build constraints leave out
		for _, file := range all {
			match, err := l.context.MatchFile(filepath.Dir(file), filepath.Base(file))
			if err != nil {
				return nil, err
			}
			if match {
				files = append(files, file)
			}
		}
	} else {
		bp, err := l.context.Import(path, dir, 0)
		if err != nil {
			return nil, err
		}
		path = bp.ImportPath
		for _, name := range bp.GoFiles {
			files = append(files, filepath.Join(bp.Dir, name))
		}
	}
	if pkg, ok := l.packages[path]; ok {
		return pkg, nil
	}
	return l.check(path, files)
}

func (l *loader) check(path string, files []string) (*packages.Package, error) {
	pkg := &packages.Package{
		ID:         path,
		PkgPath:    path,
		Fset:       l.fset,
		Imports:    map[string]*packages.Package{},
		TypesSizes: types.SizesFor("gc", l.context.GOARCH),
		TypesInfo: &types.Info{
			Types:        map[ast.Expr]types.TypeAndValue{},
			Defs:         map[*ast.Ident]types.Object{},
			Uses:         map[*ast.Ident]types.Object{},
			Implicits:    map[ast.Node]types.Object{},
			Instances:    map[*ast.Ident]types.Instance{},
			Scopes:       map[ast.Node]*types.Scope{},
			Selections:   map[*ast.SelectorExpr]*types.Selection{},
			FileVersions: map[*ast.File]string{},
		},
	}
	l.packages[path] = pkg
	for _, name := range files {
		file, err := parser.ParseFile(l.fset, name, nil, parser.ParseComments|parser.SkipObjectResolution)
		if err != nil {
			return nil, err
		}
		pkg.Syntax = append(pkg.Syntax, file)
		pkg.CompiledGoFiles = append(pkg.CompiledGoFiles, name)
		pkg.GoFiles = append(pkg.GoFiles, name)
	}
	config := types.Config{
		Importer: importer{l, pkg},
		Sizes:    pkg.TypesSizes,
	}
	types, err := config.Check(path, l.fset, pkg.Syntax, pkg.TypesInfo)
	if err != nil {
		return nil, fmt.Errorf("type-checking %s: %w", path, err)
	}
	pkg.Types = types
	pkg.Name = types.Name()
	return pkg, nil
}

// The importer of one package, which records the packages it imports
type importer struct {
	loader *loader
	pkg    *packages.Package
}

func (i importer) Import(path string) (*types.Package, error) {
	return i.ImportFrom(path, "", 0)
}

func (i importer) ImportFrom(path, dir string, mode types.ImportMode) (*types.Package, error) {
	if path == "unsafe" {
		return types.Unsafe, nil
	}
	if len(i.pkg.CompiledGoFiles) > 0 && dir == "" {
		dir = filepath.Dir(i.pkg.CompiledGoFiles[0])
	}
	imported, err := i.loader.load(path, dir)
	if err != nil {
		return nil, err
	}
	i.pkg.Imports[path] = imported
	return imported.Types, nil
}

func main() {
	goroot := flag.String("goroot", "", "the root of the Go SDK, for the standard library's sources")
	files := packageFiles{}
	flag.Var(files, "pkg", "the files of an imported package, as <import path>=<file>,...")
	flag.Parse()
	if flag.NArg() != 1 || *goroot == "" {
		flag.Usage()
		os.Exit(2)
	}
	if err := run(*goroot, files, flag.Arg(0)); err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
}

func run(goroot string, files packageFiles, source string) error {
	context := build.Default
	context.GOROOT = goroot
	context.GOPATH = ""
	context.GOOS = "linux"
	context.GOARCH = "amd64"
	context.CgoEnabled = false
	l := &loader{token.NewFileSet(), context, files, map[string]*packages.Package{}}
	root, err := l.check("uses", []string{source})
	if err != nil {
		return err
	}
	graph, err := checker.Analyze([]*analysis.Analyzer{sa1019.Analyzer}, []*packages.Package{root}, nil)
	if err != nil {
		return err
	}
	for _, action := range graph.Roots {
		if action.Err != nil {
			return action.Err
		}
		for _, diagnostic := range action.Diagnostics {
			fmt.Printf("%s: %s (SA1019)\n", l.fset.Position(diagnostic.Pos), diagnostic.Message)
		}
	}
	return nil
}
