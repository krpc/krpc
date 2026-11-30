#!/usr/bin/env python3
"""Runs the gates a change passes before a pull request, and prints one verdict.

The gates are a build of every target, whose log must hold build progress
messages only, and the full headless test suite, //:test. The build runs first,
so its log shows the output of every action the tests need. Bazel prints an
action's warnings only when the action runs, so an action cached from an
earlier build hides its warnings. Pass --clean to start from an empty output
tree, as the release does.

The verdict names the commit, and whether the tree had changes beyond it. The
gates fail when the tree changes during the run.
"""

import argparse
import hashlib
import re
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

# Output flags that keep the log one message per line, in plain text
OUTPUT_FLAGS = ["--color=no", "--curses=no", "--show_progress_rate_limit=10"]

# The lines a clean build log holds. An indented line continues the line above it.
PROGRESS = [
    re.compile(pattern)
    for pattern in [
        r"Starting local Bazel server",
        r"Extracting Bazel installation",
        r"Computing main repo mapping:",
        r"Loading:",
        r"Analyzing:",
        r"\[[\d,]+ / [\d,]+\]",
        r"INFO: Invocation ID:",
        r"INFO: Checking for file changes",
        r"INFO: Current date is",
        r"INFO: Build option .* has changed, discarding analysis cache",
        r"INFO: Analyzed \d+ targets?",
        r"INFO: Found \d+ ",
        r"INFO: Elapsed time:",
        r"INFO: \d+ process(es)?:",
        r"INFO: Build completed successfully",
    ]
]


def unclean_lines(log):
    """The lines of a build log other than progress messages."""
    found = []
    previous_is_progress = True
    for line in log.splitlines():
        if not line.strip():
            continue
        if line[0].isspace():
            is_progress = previous_is_progress
        else:
            is_progress = any(pattern.match(line) for pattern in PROGRESS)
        if not is_progress:
            found.append(line)
        previous_is_progress = is_progress
    return found


def test_summary(log):
    """The `Executed N out of M tests` line of a test log, or None."""
    for line in reversed(log.splitlines()):
        if line.startswith("Executed "):
            return line.strip()
    return None


# The summary line of a test that did not pass
FAILED = re.compile(r"//\S+\s+(\(cached\) )?(FAILED|TIMEOUT|NO STATUS|INCOMPLETE)")


def failed_tests(log):
    """The summary lines of the tests that did not pass."""
    return [line.strip() for line in log.splitlines() if FAILED.match(line)]


def git(*arguments):
    return subprocess.run(
        ["git", *arguments], cwd=ROOT, capture_output=True, check=True
    ).stdout


def tree_state():
    """The commit, whether the tree has changes, and a digest of those changes."""
    commit = git("rev-parse", "--short", "HEAD").decode().strip()
    status = git("status", "--porcelain", "-z", "--untracked-files=all")
    digest = hashlib.sha256(status + git("diff", "HEAD", "--binary"))
    for entry in status.decode().split("\0"):
        if entry.startswith("?? "):
            path = ROOT / entry[3:]
            if path.is_file():
                digest.update(path.read_bytes())
    return commit, bool(status), digest.hexdigest()


def bazel(*arguments):
    """Run a bazel command, echoing its output, and return its status and log."""
    command = ["bazel", *arguments]
    print(f"$ {' '.join(command)}", flush=True)
    with subprocess.Popen(
        command,
        cwd=ROOT,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        errors="replace",
    ) as process:
        assert process.stdout is not None
        lines = []
        for line in process.stdout:
            sys.stdout.write(line)
            sys.stdout.flush()
            lines.append(line)
    return process.returncode, "".join(lines)


def run_gates(arguments):
    """Run the gates, and return the problems found and the test summary."""
    if arguments.clean:
        status, _ = bazel("clean")
        if status != 0:
            return [f"bazel clean failed with exit status {status}"], None

    status, log = bazel("build", *OUTPUT_FLAGS, "//...")
    if status != 0:
        return [f"bazel build //... failed with exit status {status}"], None
    unclean = unclean_lines(log)
    if unclean:
        listing = "\n".join(f"  {line}" for line in unclean)
        return [f"the build log holds output other than progress:\n{listing}"], None

    test_flags = ["--nocache_test_results"] if arguments.clean else []
    targets = ["//:test", *arguments.targets]
    status, log = bazel("test", *OUTPUT_FLAGS, *test_flags, *targets)
    summary = test_summary(log)
    if status != 0:
        problems = [f"bazel test failed with exit status {status}"]
        problems += [f"  {line}" for line in failed_tests(log)]
        return problems, summary
    return [], summary


def main():
    assert __doc__ is not None
    parser = argparse.ArgumentParser(
        description=__doc__.splitlines()[0],
        epilog="Run it in the background: the gates take several minutes.",
    )
    parser.add_argument(
        "--clean",
        action="store_true",
        help="clean the output tree first, and run every test with no cached results",
    )
    parser.add_argument(
        "targets",
        nargs="*",
        metavar="TARGET",
        help="more test targets to run with //:test, such as //doc:linkcheck",
    )
    arguments = parser.parse_args()

    if shutil.which("bazel") is None:
        sys.exit("gates: FAIL, bazel is not installed")

    commit, dirty, before = tree_state()
    problems, summary = run_gates(arguments)
    if tree_state()[2] != before:
        problems.append("the tree changed during the run")

    tree = f"{commit} with uncommitted changes" if dirty else f"{commit}, a clean tree"
    print()
    if problems:
        print("\n".join(problems))
        print(f"gates: FAIL on {tree}")
        sys.exit(1)
    print(f"gates: PASS on {tree}, the build log is clean, {summary}")


if __name__ == "__main__":
    main()
