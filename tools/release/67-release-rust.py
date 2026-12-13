#!/usr/bin/env python3
"""Publishes the Rust client to crates.io.

cargo publishes a directory, so the step unpacks the crate Bazel assembled and
publishes that. cargo first builds the package against the latest releases of
its dependencies, as a user's build does. Requires cargo and CRATES_IO_TOKEN.
"""

import os
import tarfile
import tempfile
from pathlib import Path

import crates
import lib


def publish(directory, env, *args):
    lib.run("cargo", "publish", "--registry=crates-io", *args, cwd=directory, env=env)


def main():
    lib.require("bazel", "cargo")
    credentials = lib.load_credentials()
    name = f"{crates.PACKAGE}-{lib.VERSION}"
    if crates.published():
        raise lib.ReleaseError(f"{name} is already on crates.io")

    lib.banner("Building and testing the Rust client")
    lib.run("bazel", "build", "//client/rust:crate")
    lib.run("bazel", "test", "//client/rust:test", "--cache_test_results=no")

    with tempfile.TemporaryDirectory() as work:
        with tarfile.open(f"bazel-bin/client/rust/{name}.crate") as crate:
            crate.extractall(work, filter="data")
        directory = Path(work, name)
        # An empty cargo home, as the user's configuration can name a credential
        # provider, which cargo uses in place of the token
        environment = dict(os.environ, CARGO_HOME=str(Path(work, "cargo-home")))

        lib.banner("Building the package with cargo")
        publish(directory, environment, "--dry-run")

        lib.banner("Publishing to crates.io")
        lib.confirm(f"Publish {name} to crates.io? (a version cannot be replaced)")
        # In the environment, as lib.run prints the arguments
        environment["CARGO_REGISTRY_TOKEN"] = credentials["CRATES_IO_TOKEN"]
        publish(directory, environment, "--no-verify")

    lib.banner("Done")
    print(
        f"docs.rs builds its documentation in a few minutes: "
        f"https://docs.rs/{crates.PACKAGE}/{lib.VERSION}"
    )


if __name__ == "__main__":
    lib.main(main)
