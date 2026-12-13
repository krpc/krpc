#!/usr/bin/env python3
"""Updates the krpc-go repository from the Go client and tags a new release of
it, which is the release of the Go module github.com/krpc/krpc-go.

Go installs a module from its git repository, and runs no generator, so the
repository holds the generated code. Once the tag is pushed, the step requests
the version from the Go module proxy, which makes pkg.go.dev list it.

A pushed tag can never move: the Go checksum database keeps the hash of its
contents, and go get fails on any other.

Uses the normal development git setup, which needs push access to
github.com/krpc/krpc-go.
"""

import shutil
import urllib.error
import urllib.request
import zipfile
from pathlib import Path

import lib
import mirror

MODULE = "github.com/krpc/krpc-go"
PROXY = "https://proxy.golang.org"


def replace_contents(directory, archive_path):
    """Replace every file of the working copy with the files of the module."""
    lib.run("git", "-C", directory, "rm", "-rq", "--ignore-unmatch", ".")
    with zipfile.ZipFile(archive_path) as archive:
        archive.extractall(directory)
    unpacked = directory / archive_path.stem
    for entry in unpacked.iterdir():
        shutil.move(entry, directory)
    unpacked.rmdir()


def request_version():
    """Have the Go module proxy fetch the version from the repository."""
    url = f"{PROXY}/{MODULE}/@v/{lib.TAG}.info"
    print(f"Requesting {url}")
    try:
        # The proxy clones the repository before it responds
        with urllib.request.urlopen(url, timeout=120):
            pass
    except (urllib.error.URLError, TimeoutError) as exception:
        raise lib.ReleaseError(
            f"could not get {MODULE} {lib.TAG} from the Go module proxy "
            f"({exception}); re-run the step to request it again"
        ) from exception


def main():
    lib.require("bazel", "git")

    lib.banner("Building and testing the Go client")
    lib.run("bazel", "build", "//client/go")
    lib.run("bazel", "test", "//client/go:test", "--cache_test_results=no")
    output = Path("bazel-bin/client/go").resolve()
    archive_path = output / f"krpc-go-{lib.VERSION}.zip"
    if not archive_path.is_file():
        raise lib.ReleaseError(f"{archive_path} was not built")

    # The working copy is kept beside the build outputs
    module = output / "module-repository"
    mirror.checkout("krpc-go", module)
    replace_contents(module, archive_path)
    mirror.release("krpc-go", module)

    lib.banner("Requesting the version from the Go module proxy")
    request_version()

    lib.banner("Done")
    print(
        f"pkg.go.dev lists it in a few minutes: https://pkg.go.dev/{MODULE}@{lib.TAG}"
    )


if __name__ == "__main__":
    lib.main(main)
