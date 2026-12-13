"""The shared part of the checks that a package assembled by Bazel builds with its own tool."""

import json
import subprocess
import sys
import tempfile
from pathlib import Path


def main(check):
    """Runs a check on the json config file the command line names, and exits with its result.

    The check takes the config and an empty directory to work in. It fails by raising a ValueError
    or a CalledProcessError.
    """
    config = json.loads(Path(sys.argv[1]).read_text())
    with tempfile.TemporaryDirectory() as work:
        try:
            check(config, Path(work).resolve())
        except (ValueError, subprocess.CalledProcessError) as exception:
            sys.exit(f"error: {exception}")
