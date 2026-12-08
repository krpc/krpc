"""Compiles a source that uses the members of a service, and writes a source holding the
compiler's deprecation warnings for each use, for a conformance testee to report: a C++ header,
or for an <out> ending in .go, a Go source of package main, or in .rs, a Rust module.

A line of the source ending in "// use: <service>.<member>" is the use of that member. A warning on
a line ending in "// setup", which holds what the uses need, is left out. A warning on any other
line fails the build. Usage:

    deprecation_signals.py <out> <source> <compiler kind> <compiler> [<flag>...]

The compiler kind is the toolchain's, such as "msvc-cl", "rustc", or "go" for
tools/build/go/deprecations, which prints the reports of staticcheck's deprecation check.
"""

import json
import os
import re
import subprocess
import sys
import tempfile

# A toolchain can turn on colors in the compiler's output
_COLOR = re.compile(r"\x1b\[[0-9;]*m")
_USE = re.compile(r"//\s*use:\s*(\S+)\s*$")
_SETUP = re.compile(r"//\s*setup\s*$")
# A warning in the form GCC and Clang print, then in the form MSVC prints
_GNU_WARNING = re.compile(
    r"^(.*?):(\d+):\d+: warning: (.*?) \[-Wdeprecated[^\]]*\]$", re.MULTILINE
)
_MSVC_WARNING = re.compile(
    r"^(.*?)\((\d+)(?:,\d+)?\): warning C4996: (.*)$", re.MULTILINE
)
_GO_REPORT = re.compile(r"^(.*?):(\d+):\d+: (.*) \(SA1019\)$", re.MULTILINE)


def _warnings(output: str) -> list[tuple[str, int, str]]:
    """The deprecation warnings a compiler printed, as the file, line and text."""
    found = [
        *_GNU_WARNING.finditer(output),
        *_MSVC_WARNING.finditer(output),
        *_GO_REPORT.finditer(output),
    ]
    return [(x[1], int(x[2]), x[3]) for x in found]


def _rustc_warnings(output: str) -> list[tuple[str, int, str]]:
    """The deprecation warnings in rustc's JSON diagnostics, as the file, line and text."""
    found = []
    for diagnostic in _diagnostics(output):
        if (diagnostic.get("code") or {}).get("code") != "deprecated":
            continue
        span = next((x for x in diagnostic["spans"] if x["is_primary"]), None)
        if span is not None:
            found.append((span["file_name"], span["line_start"], diagnostic["message"]))
    return found


def _diagnostics(output: str) -> list[dict]:
    """rustc's JSON diagnostics, skipping the lines of its output that are not JSON, such as
    the report of a compiler crash"""
    return [json.loads(x) for x in output.splitlines() if x.startswith("{")]


def _rendered(output: str) -> str:
    """The text of rustc's output, as rustc prints it without --error-format"""
    return "".join(
        (json.loads(x).get("rendered") or "") if x.startswith("{") else x + "\n"
        for x in output.splitlines()
    )


def _signals(source: str, warnings: list[tuple[str, int, str]]) -> dict[str, list[str]]:
    with open(source, encoding="utf-8") as lines:
        tags = dict(enumerate(lines, start=1))
    signals = {x[1]: [] for x in map(_USE.search, tags.values()) if x}
    for path, line, text in warnings:
        if os.path.normcase(os.path.normpath(path)) != os.path.normcase(
            os.path.normpath(source)
        ):
            raise ValueError(
                "A warning in generated code: %s:%d: %s" % (path, line, text)
            )
        use = _USE.search(tags[line])
        if use:
            signals[use[1]].append(text)
        elif not _SETUP.search(tags[line]):
            raise ValueError(
                "A warning on line %d, which uses no member: %s" % (line, text)
            )
    return signals


def _literal(text: str) -> str:
    """A C++ or Go string literal. A JSON string of ASCII characters only is also a valid one."""
    return json.dumps(text)


def _rust_literal(text: str) -> str:
    """A Rust string literal."""
    escaped = "".join(
        x if x.isascii() and x.isprintable() and x not in '"\\' else "\\u{%x}" % ord(x)
        for x in text
    )
    return '"%s"' % escaped


def _check_flags(kind: str, flags: list[str], scratch: str) -> list[str]:
    """The flags that check the source for warnings, with no output. The MSVC toolchain turns
    off C4996, a level 3 warning, and the default warning level is 1. rustc writes the crate's
    metadata, to the scratch directory."""
    if kind == "go":
        return flags
    if kind == "rustc":
        return [*flags, "--error-format=json", "--emit=metadata", "--out-dir", scratch]
    if kind != "msvc-cl":
        return [*flags, "-fsyntax-only"]
    flags = [x for x in flags if x.lower() not in ("/wd4996", "-wd4996", "/c", "-c")]
    return [*flags, "/W3", "/Zs"]


def _output(kind: str, result: subprocess.CompletedProcess[str]) -> str:
    """The compiler's output, as it prints it to a terminal"""
    if kind == "rustc":
        return _rendered(result.stderr)
    return _COLOR.sub("", result.stdout + result.stderr)


def _compiler_warnings(
    kind: str, result: subprocess.CompletedProcess[str], output: str
) -> list[tuple[str, int, str]]:
    """The deprecation warnings of the compiler's output"""
    if kind == "rustc":
        return _rustc_warnings(result.stderr)
    return _warnings(output)


def main() -> int:
    out, source, kind, compiler, *flags = sys.argv[1:]
    with tempfile.TemporaryDirectory() as scratch:
        result = subprocess.run(
            [compiler, *_check_flags(kind, flags, scratch)],
            capture_output=True,
            encoding="utf-8",
            errors="replace",
            check=False,
        )
    output = _output(kind, result)
    if result.returncode != 0:
        sys.stderr.write(output)
        return result.returncode
    try:
        signals = _signals(source, _compiler_warnings(kind, result, output))
    except ValueError as exn:
        sys.stderr.write("%s\n%s" % (exn, output))
        return 1
    if out.endswith(".go"):
        text = _go_source(signals)
    elif out.endswith(".rs"):
        text = _rust_module(source, signals)
    else:
        text = _header(source, signals)
    with open(out, "w", encoding="utf-8", newline="\n") as file:
        file.write(text)
    return 0


def _header(source: str, signals: dict[str, list[str]]) -> str:
    lines = [
        "// The compiler's deprecation warnings for %s, generated." % source,
        "#pragma once",
        "",
        "#include <map>",
        "#include <string>",
        "#include <vector>",
        "",
        "static const std::map<std::string, std::vector<std::string>>",
        "    kDeprecationSignals = {",
    ]
    for member, texts in sorted(signals.items()):
        items = ", ".join(_literal(x) for x in texts)
        lines.append("        {%s, {%s}}," % (_literal(member), items))
    return "\n".join([*lines, "};", ""])


def _rust_module(source: str, signals: dict[str, list[str]]) -> str:
    lines = [
        "//! The compiler's deprecation warnings for %s, generated." % source,
        "",
        "pub const DEPRECATION_SIGNALS: &[(&str, &[&str])] = &[",
    ]
    for member, texts in sorted(signals.items()):
        items = ", ".join(_rust_literal(x) for x in texts)
        lines.append("    (%s, &[%s])," % (_rust_literal(member), items))
    return "\n".join([*lines, "];", ""])


def _go_source(signals: dict[str, list[str]]) -> str:
    lines = [
        "// Code generated by deprecation_signals.py. DO NOT EDIT.",
        "",
        "package main",
        "",
        '// The deprecation reports for each use, by its "// use:" tag',
        "var deprecationSignals = map[string][]string{",
    ]
    for member, texts in sorted(signals.items()):
        items = ", ".join(_literal(x) for x in texts)
        lines.append("\t%s: {%s}," % (_literal(member), items))
    return "\n".join([*lines, "}", ""])


if __name__ == "__main__":
    sys.exit(main())
