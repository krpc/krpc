"""KSP with kRPC and its test add-on built from this repository with Bazel.

`bazel run //tools/game:test-ksp` and `bazel run //tools/game:run-ksp` pass this game as
`--game bazel_ksp:BazelKSP`, so each install builds and installs the current sources.
"""

import os
import subprocess

from krpctools.game.ksp import KSP

# The test-only assemblies the release omits. TestingTools is the add-on the tests drive the
# game with. KRPC.Benchmark is the benchmark service, which TestServer also loads, so an
# in-game measurement and a game-less one are the same measurement.
_ADDON_TARGETS = [
    "//tools/TestingTools:TestingTools",
    "//tools/benchmarks:KRPC.Benchmark.net472",
]

# The environment variables that carry the outputs of build() to each game of the run, so the
# games of a run with -n install the same build without calling Bazel
_KRPC_VARIABLE = "KRPC_TEST_KRPC_ARCHIVE"
_ADDON_VARIABLE = "KRPC_TEST_ADDON_FILES"


def repo_root():
    """The repository root: BUILD_WORKSPACE_DIRECTORY under `bazel run`, else the nearest
    directory above the working directory with a MODULE.bazel. The variable comes first, as
    the runfiles tree sits under an execroot with a MODULE.bazel of its own."""
    workspace = os.environ.get("BUILD_WORKSPACE_DIRECTORY")
    if workspace:
        return workspace
    path = os.getcwd()
    while not os.path.exists(os.path.join(path, "MODULE.bazel")):
        parent = os.path.dirname(path)
        if parent == path:
            raise RuntimeError(
                "Could not find the repository root (MODULE.bazel) above %s"
                % os.getcwd()
            )
        path = parent
    return path


def _outputs(targets):
    # rules_dotnet writes outputs to a configuration-specific directory, so ask Bazel for
    # their paths
    output = subprocess.check_output(
        [
            "bazel",
            "cquery",
            "--output=starlark",
            "--starlark:expr="
            'str(target.label) + "\\t" + " ".join('
            "[f.path for f in target.files.to_list()])",
            "set(%s)" % " ".join(targets),
        ],
        cwd=repo_root(),
        text=True,
    )
    outputs = {}
    for line in output.splitlines():
        label, _, paths = line.partition("\t")
        # The label as cquery prints it, //tools/name:name or @@//tools/name:name
        outputs["//" + label.partition("//")[2]] = [
            os.path.join(repo_root(), path) for path in paths.split()
        ]
    return outputs


def build(krpc=True):
    """Build the add-on, and kRPC unless krpc is false, and record their paths in the
    environment for every game the run installs into."""
    targets = list(_ADDON_TARGETS)
    if krpc:
        targets.append("//:krpc")
    subprocess.check_call(["bazel", "build", *targets], cwd=repo_root())
    outputs = _outputs(targets)
    if krpc:
        # The archive's name embeds the version
        os.environ[_KRPC_VARIABLE] = outputs["//:krpc"][-1]
    os.environ[_ADDON_VARIABLE] = os.pathsep.join(
        path for target in _ADDON_TARGETS for path in outputs[target]
    )


class BazelKSP(KSP):
    """KSP with the kRPC release archive and the add-on from `bazel build`: the build from
    prepare, or else a build at each install."""

    def prepare(self):
        build(krpc=self.krpc is None)

    def install(self, mods=()):
        if _ADDON_VARIABLE not in os.environ:
            self.prepare()
        super().install(mods)

    def krpc_source(self):
        if self.krpc is not None:
            return self.krpc, None
        return os.environ[_KRPC_VARIABLE], None

    def addon_files(self):
        return os.environ[_ADDON_VARIABLE].split(os.pathsep)

    def run_command(self, mods):
        return (
            "bazel run //tools/game:run-ksp -- --load-game=krpctest"
            + self._mods_option(mods)
        )
