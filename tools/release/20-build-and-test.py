#!/usr/bin/env python3
"""Runs the gates from a clean output tree, and the docs link check, locally.

tools/gates.py --clean builds everything, checks the build log is clean, and
runs every test with no cached results. Pass --expunge to also discard the
downloaded toolchains.
"""

import argparse
import sys

import lib


def main():
    assert __doc__ is not None
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument(
        "--expunge",
        action="store_true",
        help="expunge the whole Bazel output base, not just the output tree",
    )
    arguments = parser.parse_args()

    lib.require("bazel")

    if arguments.expunge:
        lib.banner("Expunging the Bazel output base")
        lib.run("bazel", "clean", "--expunge")

    lib.banner("Running the gates and the link check")
    lib.run(sys.executable, "tools/gates.py", "--clean", "//doc:linkcheck")

    lib.banner("Done")
    print("Next: tools/release/30-tag.py")


if __name__ == "__main__":
    lib.main(main)
