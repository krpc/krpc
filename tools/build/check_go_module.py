"""Checks that a Go module assembled by Bazel builds with the go command, as it does for a user.

  check_go_module.py CONFIG

CONFIG is the json file the go_module_test rule writes. It names the go command, the files of the
module, the packages the module should hold and a GOPATH tree with the sources of its dependencies.

Builds and vets every package of the module. The go command runs offline, so each module in go.mod
is replaced with its sources from the tree.
"""

import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path


def copy(files, directory):
    """Copies each file to its path in the directory."""
    for path, source in files.items():
        target = directory / path
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)


def check(config, work):
    module = work / "module"
    copy(config["module"], module)
    # A copy, as Bazel makes the tree read-only
    tree = Path(config["gopath"], "src")
    sources = work / "src"
    copy({x.relative_to(tree): x for x in tree.rglob("*") if x.is_file()}, sources)

    go = os.path.abspath(config["go"])
    env = {
        **os.environ,
        "CGO_ENABLED": "0",
        "GOCACHE": str(work / "cache"),
        "GOENV": "off",
        "GOFLAGS": "",
        "GOPATH": str(work / "gopath"),
        "GOPROXY": "off",
        "GOROOT": os.path.dirname(os.path.dirname(go)),
        "GOTELEMETRY": "off",
        "GOTOOLCHAIN": "local",
        "GOWORK": "off",
    }

    def run(*args):
        return subprocess.run(
            [go, *args],
            cwd=module,
            env=env,
            stdout=subprocess.PIPE,
            text=True,
            check=True,
        ).stdout

    # The module keeps its own go.mod, and the go command reads the copy with the replacements
    replaced = work / "replaced.mod"
    shutil.copyfile(module / "go.mod", replaced)
    manifest = json.loads(run("mod", "edit", "-json"))
    for require in manifest["Require"]:
        path = require["Path"]
        (sources / path).mkdir(parents=True, exist_ok=True)
        (sources / path / "go.mod").write_text(
            f"module {path}\n\ngo {manifest['Go']}\n"
        )
        run("mod", "edit", f"-replace={path}={sources / path}", str(replaced))
    env["GOFLAGS"] = f"-modfile={replaced}"

    packages = set(run("list", "./...").split())
    expected = set(config["packages"])
    if packages != expected:
        raise ValueError(
            f"the module is missing packages {sorted(expected - packages)} "
            f"and has unexpected packages {sorted(packages - expected)}"
        )
    run("build", "./...")
    run("vet", "./...")


def main():
    config = json.loads(Path(sys.argv[1]).read_text())
    with tempfile.TemporaryDirectory() as work:
        try:
            check(config, Path(work).resolve())
        except (ValueError, subprocess.CalledProcessError) as exception:
            print(f"error: {exception}", file=sys.stderr)
            return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
