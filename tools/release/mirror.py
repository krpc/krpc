"""Releasing a client through a repository of its own.

The Arduino library and the Go module are each installed from a git
repository, krpc-arduino and krpc-go, which holds only what a release of it
ships. A release replaces the contents of its main branch and tags the commit.

Uses the normal development git setup, which needs push access to the
repository over SSH.
"""

import lib

# The repositories the release scripts push to
REPOSITORIES = ("krpc-arduino", "krpc-go")


def _url(repository):
    return f"git@github.com:krpc/{repository}"


def has_tag(repository):
    """Whether the repository has this release's tag."""
    return bool(
        lib.capture("git", "ls-remote", _url(repository), f"refs/tags/{lib.TAG}")
    )


def checkout(repository, directory):
    """Make the directory a working copy of the tip of the repository's main
    branch. It is kept between runs, so a later run fetches only the difference.
    """
    lib.banner(f"Checking out the {repository} repository")
    if not directory.is_dir():
        lib.run("git", "clone", _url(repository), directory)
        return
    git = ("git", "-C", directory)
    lib.run(*git, "fetch", "--tags", "origin", "main")
    lib.run(*git, "reset", "--hard", "origin/main")
    lib.run(*git, "clean", "-fdx")


def release(repository, directory):
    """Push the contents of the working copy to the repository, and tag them as
    the release.
    """
    git = ("git", "-C", directory)
    commit = lib.capture("git", "rev-parse", "HEAD")

    lib.banner(f"Updating the {repository} repository")
    lib.run(*git, "add", "--all")
    changed = lib.capture(*git, "status", "--porcelain")
    tagged = lib.succeeds(*git, "rev-parse", "-q", "--verify", f"refs/tags/{lib.TAG}")
    if tagged and not lib.succeeds(*git, "diff", "--cached", "--quiet", lib.TAG):
        raise lib.ReleaseError(
            f"{lib.TAG} in {directory} has other contents; run the step from the "
            f"commit it was made from, or delete the tag if it was never pushed"
        )
    if changed:
        lib.run(*git, "--no-pager", "diff", "--cached", "--stat")
    lib.confirm(f"Push the contents of {directory} to krpc/{repository}?")
    if changed:
        lib.run(
            *git,
            "commit",
            "--quiet",
            "-m",
            f"Updated from https://github.com/krpc/krpc commit {commit}",
        )
    lib.run(*git, "push", "origin", "main")

    lib.banner(f"Tagging the {repository} release")
    lib.confirm(f"Tag and push {repository} {lib.TAG}?")
    # A tag left by an earlier run is pushed again, so the step can be re-run
    # after a failed push
    if not tagged:
        lib.run(*git, "tag", "-a", lib.TAG, "-m", lib.TAG)
    lib.run(*git, "push", "origin", f"refs/tags/{lib.TAG}")
