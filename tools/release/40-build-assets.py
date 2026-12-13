#!/usr/bin/env python3
"""Builds all the release assets and collects them in the assets/ directory,
ready for uploading to the GitHub release.
"""

import shutil
from pathlib import Path

import lib

TARGETS = (
    "//:krpc",
    "//client/cnano",
    "//client/cpp",
    "//client/csharp",
    "//client/go",
    "//client/java",
    "//client/js",
    "//client/lua",
    "//client/python",
    "//client/rust:crate",
    "//tools/krpctools",
)


def assets():
    return [
        Path(path.format(version=lib.VERSION))
        for path in (
            "bazel-bin/krpc-{version}.zip",
            "bazel-bin/client/cnano/krpc-cnano-{version}.zip",
            "bazel-bin/client/cpp/krpc-cpp-{version}.zip",
            "bazel-bin/client/csharp/KRPC.Client.{version}.nupkg",
            "bazel-bin/client/go/krpc-go-{version}.zip",
            "bazel-bin/client/java/krpc-java-{version}.jar",
            "bazel-bin/client/js/krpc-js-{version}.tgz",
            "bazel-bin/client/lua/krpc-lua-{version}.zip",
            "bazel-bin/client/python/krpc-{version}-py3-none-any.whl",
            "bazel-bin/client/rust/krpc-rust-{version}.crate",
            "bazel-bin/tools/krpctools/krpctools-{version}-py3-none-any.whl",
        )
    ]


def main():
    lib.require("bazel")
    files = assets()

    lib.banner("Building the release assets")
    lib.run("bazel", "build", *TARGETS)

    lib.banner("Collecting assets into assets/")
    directory = Path("assets")
    if directory.is_dir() and any(directory.iterdir()):
        lib.confirm("assets/ is not empty and will be replaced. Continue?")
    shutil.rmtree(directory, ignore_errors=True)
    directory.mkdir()
    for asset in files:
        if not asset.is_file():
            raise lib.ReleaseError(f"{asset} was not built")
        shutil.copy(asset, directory)

    lib.banner("Done")
    for path in sorted(directory.iterdir()):
        print(f"{path.stat().st_size:>12}  {path.name}")
    print()
    print(f"{len(files)} assets.")
    print("Next: tools/release/50-release-github.py")


if __name__ == "__main__":
    lib.main(main)
