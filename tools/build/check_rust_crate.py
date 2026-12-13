"""Checks that a Rust crate assembled by Bazel builds with cargo, as it does for a user.

  check_rust_crate.py CONFIG

CONFIG is the json file the rust_crate_build_test rule writes. It names the tools, the packaged
crate, the packages it can depend on and its features.

Builds the crate with its default features, with none and with each one alone, then its
documentation. cargo runs offline, with the packages as its registry.
"""

import hashlib
import json
import os
import shlex
import subprocess
import tarfile
from pathlib import Path

import package_check


def unpack(package, directory):
    """Unpacks a .crate file, and returns the directory it holds."""
    with tarfile.open(package) as tar:
        root = tar.getnames()[0].split("/")[0]
        tar.extractall(directory, filter="data")
    return directory / root


def vendor(packages, directory):
    """Lays the packages out as the directory source cargo reads."""
    for package in packages:
        checksum = hashlib.sha256(Path(package).read_bytes()).hexdigest()
        (unpack(package, directory) / ".cargo-checksum.json").write_text(
            json.dumps({"files": {}, "package": checksum})
        )


def write_linker(config, path):
    """Writes a linker command for rustc, as the toolchain's paths are relative to this directory."""
    command = shlex.join([config["linker"], *config["link_args"]])
    path.write_text(f'#!/bin/sh\ncd {shlex.quote(os.getcwd())}\nexec {command} "$@"\n')
    path.chmod(0o755)


def check(config, work):
    crate = unpack(config["crate"], work)
    home = work / "home"
    home.mkdir()
    vendor(config["packages"], work / "vendor")
    write_linker(config, work / "linker")
    (home / "config.toml").write_text(
        f"""
[source.crates-io]
replace-with = "vendor"

[source.vendor]
directory = "{work}/vendor"

[target.{config["target"]}]
linker = "{work}/linker"
"""
    )
    env = {
        **os.environ,
        "CARGO_HOME": str(home),
        "CARGO_NET_OFFLINE": "true",
        "CARGO_TARGET_DIR": str(work / "target"),
        "RUSTC": os.path.abspath(config["rustc"]),
        "RUSTDOC": os.path.abspath(config["rustdoc"]),
        "RUSTFLAGS": "-Dwarnings",
        "RUSTDOCFLAGS": "-Dwarnings",
    }
    cargo = os.path.abspath(config["cargo"])

    def run(*args):
        print("cargo", *args, flush=True)
        subprocess.run([cargo, *args], cwd=crate, env=env, check=True)

    run("check")
    run("check", "--no-default-features")
    for feature in config["features"]:
        run("check", "--no-default-features", "--features", feature)
    run("doc", "--no-deps")


if __name__ == "__main__":
    package_check.main(check)
