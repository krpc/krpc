"""How to start an example program in each language.

Python runs from its source. The other languages run the binary Bazel builds for each example,
which build() builds and locates before the tests run."""

from __future__ import annotations

import os
import pathlib
import shutil
import subprocess
import sys
from collections.abc import Callable, Iterable
from dataclasses import dataclass

REPO = pathlib.Path(__file__).resolve().parent.parent.parent


@dataclass(frozen=True)
class Command:
    argv: list[str]
    env: dict[str, str]
    # The working directory the program needs, or None to run it in an empty one
    cwd: pathlib.Path | None = None


@dataclass(frozen=True)
class Language:
    # The Bazel target that builds an example, from its path under the scripts folder, or None
    # for a language that runs from source
    target: Callable[[pathlib.PurePath], str] | None
    # The command, from the built program, or for a language that runs from source the
    # example's file, and the example's path under the scripts folder
    command: Callable[[pathlib.Path, pathlib.PurePath], Command]


def _python(path: pathlib.Path, _: pathlib.PurePath) -> Command:
    # The test run's interpreter, with its path, which holds the client built from this tree
    env = dict(os.environ, PYTHONPATH=os.pathsep.join(sys.path))
    return Command([sys.executable, "-u", str(path)], env)


def _binary(path: pathlib.Path, _: pathlib.PurePath) -> Command:
    # C's standard output to a file is flushed a block at a time, so a looping example stopped
    # after a few seconds can appear to print nothing. stdbuf flushes it a line at a time.
    stdbuf = shutil.which("stdbuf")
    prefix = [stdbuf, "-oL"] if stdbuf else []
    return Command([*prefix, str(path)], dict(os.environ))


def _dotnet(path: pathlib.Path, _: pathlib.PurePath) -> Command:
    # The launcher finds the .NET runtime through RUNFILES_DIR, and the runtime finds the
    # assemblies by paths relative to the working directory
    runfiles = path.with_name(path.name + ".runfiles")
    env = dict(os.environ, RUNFILES_DIR=str(runfiles))
    return Command([str(path)], env, runfiles)


def _node(runner: pathlib.Path, example: pathlib.PurePath) -> Command:
    # The launcher needs BAZEL_BINDIR, which "." sets for a program run outside a build
    env = dict(os.environ, BAZEL_BINDIR=".")
    return Command([str(runner), example.as_posix()], env)


class Languages:
    """The languages whose examples run, for the examples in one Bazel package's
    src/scripts folder.

    Each compiled language builds its examples with a target in the package, one per file, as
    <prefix>/src/scripts/<path>. js_runner runs the JavaScript examples."""

    def __init__(
        self,
        package: str,
        js_runner: str,
        cpp: str = "compile-scripts-cpp",
        java: str = "compile-scripts-java",
        go: str = "compile-scripts-go",
        rust: str = "compile-scripts-rust",
        cnano: str = "compile-scripts-cnano",
        lua: str = "run-scripts-lua",
        csharp: str = "compile-scripts-csharp-exes",
        preload: str | None = None,
    ):
        self.scripts = REPO / package.removeprefix("//") / "src" / "scripts"

        def target(prefix: str) -> Callable[[pathlib.PurePath], str]:
            return lambda path: (
                "%s:%s/src/scripts/%s"
                % (
                    package,
                    prefix,
                    path.as_posix(),
                )
            )

        self.languages = {
            "python": Language(None, _python),
            "cpp": Language(target(cpp), _binary),
            "java": Language(target(java), _binary),
            "go": Language(target(go), _binary),
            "rust": Language(target(rust), _binary),
            "cnano": Language(target(cnano), _binary),
            "lua": Language(target(lua), _binary),
            "csharp": Language(target(csharp), _dotnet),
            "js": Language(lambda _: js_runner, _node),
        }
        # The library that moves the examples' connections to the game, built only on Linux
        self._preload = preload
        # The built example binaries, by target
        self._executables: dict[str, pathlib.Path] = {}

    def build(self, examples: Iterable[tuple[str, pathlib.PurePath]]) -> None:
        """Builds the binaries of the given examples, as language and path, and records
        where they are."""
        targets = sorted(
            {
                target(path)
                for language, path in examples
                if (target := self.languages[language].target) is not None
            }
        )
        if self._preload is not None and sys.platform.startswith("linux"):
            targets.append(self._preload)
        if not targets:
            return
        subprocess.check_call(["bazel", "build", *targets], cwd=REPO)
        output = subprocess.check_output(
            [
                "bazel",
                "cquery",
                "--output=starlark",
                "--starlark:expr="
                'str(target.label) + "\\t" + target.files_to_run.executable.path',
                "set(%s)" % " ".join(targets),
            ],
            cwd=REPO,
            text=True,
        )
        # The paths are relative to the execution root
        root = pathlib.Path(
            subprocess.check_output(
                ["bazel", "info", "execution_root"], cwd=REPO, text=True
            ).strip()
        )
        for line in output.splitlines():
            label, _, path = line.partition("\t")
            # The label as cquery prints it, //doc:name or @@//doc:name
            self._executables["//" + label.partition("//")[2]] = root / path

    def preload(self) -> pathlib.Path:
        """The library that moves the examples' connections to the game."""
        assert self._preload is not None
        return self._executables[self._preload]

    def command(self, language: str, path: pathlib.PurePath) -> Command:
        spec = self.languages[language]
        if spec.target is None:
            return spec.command(self.scripts / path, path)
        return spec.command(self._executables[spec.target(path)], path)
