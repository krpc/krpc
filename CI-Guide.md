# CI Guide

How the GitHub Actions setup works, and why. The workflows are in `.github/workflows/`, the
composite actions they share in `.github/actions/`, and the Bazel settings CI uses in the `ci`
configs of `.bazelrc`.

## Workflows

| Workflow | Runs on | Does |
| --- | --- | --- |
| `ci` | pull request to `main` or `release/**`, merge queue, manual, `daily` | Builds and tests everything |
| `post-merge` | push to `main` or `release/**` | Keeps the caches, and attaches the merge queue run's artifacts |
| `daily` | 04:37 UTC each day, manual | Runs `ci` on `main` with the daily jobs, and tracks a failure in an issue |
| `prune-caches` | push to `main`, manual | Deletes the caches no later run can restore |
| `flaky-tests` | completion of a `ci` run | Comments on the pull request when a test passed only on a retry |
| `changelog-hints` | pull request (`pull_request_target`) | Comments on the pull request about its changelog fragment |
| `docs` | push to `main`, `v*` tag | Publishes the documentation site to `gh-pages` |

## The Merge Queue

A pull request merges through the merge queue. The queue tests the tree `main` will have after
the merge, so two pull requests that pass on their own cannot break `main` together. It uses the
merge commit method, and requires a single check, `all-checks-passed`. "Require branches to be
up to date" is off, as the queue already tests each pull request on the latest `main`.

`all-checks-passed` needs every other job in `ci` and fails if any of them failed or was
cancelled. One required check means the branch protection settings never change when a job is
added or renamed. A new job goes in its `needs` list, or it gates nothing.

The queue fast-forwards `main` to the commit its run tested, so the push runs `post-merge` in
place of `ci`. Its `update-caches` job refreshes the caches that later runs restore (see
[Caches](#caches)). Its `copy-artifacts` job attaches the merge queue run's artifacts, so `main`
still lists its builds. Its list of artifacts must match what the `ci` jobs upload. The
`merge-group-run` action finds the merge queue run for the pushed commit, and waits for it to
finish. A direct push to `main` has no merge queue run, and attaches nothing.

A failed job removes the pull request from the queue once `all-checks-passed` reports. Failed
jobs cannot be re-run into the same queue entry, and queueing the pull request again starts a
new run. This is why CI retries the steps that fail for reasons outside the change (see
[Flakes](#flakes)).

## Maintenance Branches

A maintenance branch, such as `release/0.8`, carries the releases of a series `main` has moved
past (`Release-Guide.md`). `ci` and `changelog-hints` run on its pull requests, matched by the
branch pattern `release/**`.

The rulesets protect it as they protect `main`, with one difference. A merge queue rule cannot
target a pattern, so a maintenance branch has no queue. Its ruleset requires `all-checks-passed`
on a pull request that is up to date with the branch. For a branch with few pull requests, this
gives the guarantee of the queue.

Its pull requests restore its own caches and those of `main`. `post-merge` saves a cache only
where its key differs from `main`'s, as a lookup finds the caches of `main` too. That leaves two
caches:

- **Bazel downloads.** The key changes with any edit to `MODULE.bazel`, so the branch's key
  diverges from `main`'s almost at once. The branch keeps its own copy, over 1 GB per OS.
  There is one maintenance branch at a time, for the series before `main`, so the copy fits
  in the 10 GB.
- **Third-party C++ libraries.** These diverge when `main` changes their versions, flags or
  toolchain.

The daily jobs run on `main` only. Run them on a pull request by hand with
`gh workflow run ci.yml --ref <branch>`.

## Jobs

### One Job per Thing Built or Tested

Each component is built and tested in a job of its own, on Linux, Windows and macOS. A broken
component then shows as the job that failed, and the jobs run in parallel. Jobs that differ only
in their Bazel targets and artifact are entries of the `linux`, `windows` and `macos` matrices, a
few lines each. A job stays outside a matrix when it produces more than one artifact, runs
something other than Bazel, runs on other events than the matrix, or is named in another job's
`needs`. A job-level `if` and `needs` cannot address a single matrix entry.

The doc examples are compiled and clang-tidied in Linux jobs of their own. The C++ examples take
most of that time, as each parses every generated service header. `build-docs-examples` compiles
the other languages on Linux, and every language on Windows. `test-docs-clangtidy-cnano`
clang-tidies the C-nano examples.

`doc/BUILD.bazel` splits the C++ examples into `CPP_SHARDS` shards, each a job,
`test-docs-examples-cpp-<n>`. A job builds its shard's `compile-scripts-cpp-<n>` and tests its
`clangtidy-cpp-<n>`, so the two share the job's setup. A change to `CPP_SHARDS` adds or removes
jobs to match.

`test-ksa` runs the kRPC for KSA tests that need no game. KSA is closed source, so CI has no
install, and `//experimental/ksa:test` skips the targets that compile against it.

Windows runs everything Linux runs, except these:

- **The serial transport tests.** They link two pseudo-terminals with socat, which has no Windows
  build. Windows tests its serial backend against a stand-in, in
  `//client/cnano:communication-serialio`.
- **clang-tidy.** It needs the libc++ headers that only the LLVM toolchain supplies.
- **`//tools/build/python:requirements.test`.** The Python lock file is resolved on Linux, so the
  target is Linux-only and `//tools/build:test` skips it elsewhere.
- **`//client/rust:crate-build-test`.** It builds the packaged Rust crate with cargo, which
  takes its linker from a shell script. Windows builds the same sources with Bazel.
- **The C++ CMake fetch scenario.** It builds protobuf and abseil from source, and on Windows
  that build is uncached and takes the job past 30 minutes. Windows builds the system scenario,
  which shows the client compiles there.

macOS runs what Windows runs, less these:

- **The serial transport tests, clang-tidy and the Rust crate test**, as on Windows.
- **clang-format and cog.** The build pins a clang-format for Linux and Windows only, so the lint
  checks that use it are skipped.
- **`KRPC.sln`.** The solution build checks project files that the Linux and Windows jobs already
  cover.

Releases are built on Linux, so only the Linux jobs upload artifacts.

### Daily Jobs

Some jobs run once a day, and in a manual run, but not for a pull request or in the merge queue:

- **The Windows and macOS jobs.** They check on those systems what the Linux jobs check, so a
  failure only one of them catches is rare enough to find a day later.
- **The jobs that check what only a release uses.** These are the CMake and vcpkg consumer
  builds and `test-tool-packages`.
- **`linux-build-benchmarks`.** The benchmarks only need to keep compiling.

The daily jobs make up much of a full run's job time, which the concurrency limit (see
[Limits](#limits)) turns into wall time. A release runs them by hand before its release
preparation pull request merges, as the release guides say.

`daily` calls `ci` as a reusable workflow with the `daily` input, which the daily jobs' conditions
test. A scheduled run calls `ci` unless the last daily run that passed it tested the commit
`main` is at, and is under five days old (`tools/ci/daily_due.py`). A failed or cancelled run
does not count, so a red commit runs again the next day. The five days keep the daily jobs'
caches inside the 7-day expiry (see [Caches](#caches)), with a day to spare for a late or dropped
scheduled run.

A manual run of `daily` always calls `ci`. A manual run of `ci` on a branch also runs the daily
jobs, which tests a change to them before it merges.

A daily run on `main` that calls `ci` reports its result in an issue (`tools/ci/daily_issue.py`).
A failed run opens an issue assigned to the maintainer, or comments on the open one, with a link
to each job that did not pass. The first run that passes closes the issue. GitHub emails the
assignee each time. GitHub's own email for a failed scheduled run goes to the last person to
change the schedule, which is the merge queue's bot.

GitHub cancels a macOS job it finds no runner for, after up to half an hour, and the run fails.
GitHub gives such a run the result `abandoned`. A run whose only failures are such jobs counts as
a pass, and closes the issue.

### Linux

The Linux Bazel jobs run in the `ghcr.io/krpc/buildenv` image (`tools/buildenv/`), pinned by
version in each job. The image holds socat for the serial transport tests, and an LLVM install
and a JDK that the Linux jobs use in place of Bazel's own (see
[Bazel Configuration](#bazel-configuration)).
The .NET SDK for the `KRPC.sln` build comes from `actions/setup-dotnet`. The container runs as
the `runner` user, so it owns the files the checkout writes.

The CMake and vcpkg consumer jobs run on the bare runner, on Linux and macOS. They need only a
compiler and the packages the `vcpkg-unix` action installs. The macOS image may have no vcpkg, so
the action clones and bootstraps one. The CMake fetch scenarios unset `CMAKE_PREFIX_PATH`,
so they build only with the dependencies they download.

### Windows

The Windows jobs use the tools the runner image ships: MSVC, Bazelisk and Git Bash. The
`bazel-fetch-windows` action writes the CI config to the system-wide `bazel.bazelrc`, with the
output root at `D:/b`. The default root, under the runner's profile, puts DLLs in the
sphinx-build runfiles past `MAX_PATH`. The action also sets `MSYS2_ARG_CONV_EXCL=*`, as Git
Bash otherwise rewrites `//pkg:target` patterns as paths.
The jobs build in `dbg` mode, whose `/DEBUG:FULL` link flag avoids the LNK4315 warning rules_cc
causes in fastbuild. In that mode the C# assemblies are not optimized.

### macOS

The macOS jobs run on the arm64 runner, with the Bazelisk and Xcode the image ships. They use the
`bazel-fetch` action, as the Linux jobs do, with the `ci-macos` config. Docker does not run on
the macOS runners, so no image can supply an LLVM. `ci-macos` builds with Xcode's clang instead,
through `apple_support`, which keeps the hermetic LLVM release out of the download cache. The
protoc of the KSP build has no arm64 release, so the action installs Rosetta.

### Limits

The workflow token is read-only, except in `prune-caches`, which deletes caches, and in the
`report` job of `daily`, which writes issues. `prune-caches` is a workflow of its own, as a
workflow that `daily` calls cannot be granted more than `daily` has.

A new push to a pull request cancels the run it superseded. The concurrency group is the pull
request's head ref. Merge queue runs, pushes and manual runs have none, and take the run id, so
nothing cancels them.
Every job times out after 30 minutes, about twice the longest job on a cache miss, so a hung job
gives its runner back instead of holding it for six hours.

The free plan runs at most 20 jobs at once. A run has more jobs than that, so jobs queue for a
runner. A run then takes at least its total job time divided by 20. A new job adds its setup to
that total, which is why `CPP_SHARDS` is small. At most 5 of the 20 can be macOS jobs, so the
macOS jobs take several rounds of a daily run.

### Dev and Release Builds

Every CI build is a dev build, versioned `0.9.0-dev`, or `0.9.0.dev0` for Python. The docs
workflow's tag builds are the exception: they set `KRPC_RELEASE=1`, which the repository rule in
`tools/build/release/release.bzl` reads, so the docs publish under the release's version. No
version string changes from one commit to the next, so compiled outputs stay cached.

Each package carries a `VERSION.txt` with the version and the commit, which names the commit a
downloaded artifact came from. The commit comes from the `--workspace_status_command` in
`.bazelrc`, and only the rule that writes `VERSION.txt` reads it. A tree with uncommitted changes
to tracked files gives the commit a `-dirty` suffix. The tests run against the Java jar and the
wheels built without `VERSION.txt`, so their results stay cached from one commit to the next.

### The Tool Packages

`test-tool-packages` installs the krpctools and Python client wheels with pip, on bare Linux,
Windows and macOS runners with Python and .NET but no Bazel. `tools/ci/smoke_test_tools.py` then runs
each krpctools command once, as a user would. It checks what the Bazel tests cannot: the package
installs, its entry points run, and the bundled .NET tools start on the runner's dotnet host.
The conformance command drives the Python client's testee, whose protobuf module the job
generates with `grpcio-tools`.

### The Solution Build

`linux-build-csharp-sln` and `windows-build-csharp-sln` build `KRPC.sln` with `dotnet`, after
`//:csproj` generates the sources it needs. Bazel globs the C# sources, but the `.csproj`
files list them, so they also run `//:csproj-test`. It catches a file missing from a project,
which a compile cannot always see.

## Bazel Configuration

The `bazel-fetch` actions turn on `ci-linux`, `ci-macos` or `ci-windows`, from the user rc file, so
every later Bazel command in a job uses it. Each includes `ci`. Keeping the settings in
`.bazelrc` lets a developer reproduce CI with `--config=ci-linux`.

- **Sandboxed.** CI builds in the processwrapper sandbox, as a developer does, so an action
  reading an undeclared file fails in CI too. The container blocks the user namespaces
  the Linux sandbox needs.
- **Every test runs.** `--nocache_test_results` runs a test even when the disk cache holds its
  result, so CI keeps catching flaky tests.
- **System LLVM on Linux.** `ci-linux` builds with the buildenv image's LLVM in place of the
  hermetic LLVM release Bazel would download. That release is about 2 GB, and GitHub keeps
  10 GB of caches per repository, so CI stores LLVM in the image instead of the download cache.
- **Installed JDK.** `ci` runs Java on an installed JDK 25, the buildenv image's on Linux and the
  runner's on Windows and macOS, in place of the 220 MB JDK Bazel would download. The default Java
  toolchain runs the compiler on that downloaded JDK, so `ci` registers one that runs it on the
  installed JDK (`tools/build/java`).
- **Xcode on macOS.** `ci-macos` builds with Xcode's clang, for the same reason as the system LLVM.
- **No `parse_headers`.** Abseil compiles each of its headers on its own as a check. That is a
  third of the compile actions a client's conformance testee needs.
- **Download retries.** A failed download is retried for about three and a half minutes, at most
  15 seconds apart. Bazel's default gives up after about 13 seconds, which a GitHub release
  download returning 500 can outlast.
- **Conformance retries.** A failing client conformance target runs up to three times (see
  [Flakes](#flakes)).

## Caches

GitHub evicts a cache unused for 7 days, and the least recently used ones over the repository's
10 GB. A cache saved by a pull request run is visible only to that pull request, and one saved
by a merge queue run is lost with the queue's branch. So the caches later runs restore are saved
by `update-caches`, in the `post-merge` run of a push to `main`. It checks each key without
restoring the cache, and builds only to fill a missing one. The Bazel download cache is the
exception: it is restored, as computing the C++ disk cache key fetches repositories. The daily
jobs run on `main` only in the daily run, which saves their caches.

The daily jobs' caches are touched once a day at most, so they are the least recently used, and
the first evicted. Two things keep them:

- **`prune-caches`.** A push to `main` deletes the caches of closed pull requests and of deleted
  branches, such as merge queue branches (`tools/ci/prune_caches.py`). No later run can restore
  them, but they count towards the 10 GB.
- **The five-day rule.** A daily run calls `ci` at least every five days, even with `main`
  unchanged.

GitHub updates its runner images often, the Windows image about once a week. A cache keyed on
the image version would then go stale every week. A vcpkg cache miss rebuilds protobuf from
source, which takes 15 to 20 minutes on Windows. So no cache is keyed on the image version alone.
Each is keyed on what its contents depend on, and an image update forces a rebuild only when it
changes one of those, such as the compiler.

| Cache | Key | Saved by |
| --- | --- | --- |
| Bazel downloads | OS, Bazel version, `MODULE.bazel` and the Python lock file | Every job that misses it |
| Bazelisk | OS and `.bazelversion` | Every job that misses it |
| Third-party C++ libraries | The libraries' Bazel actions | `update-caches`, `windows-test-client-cpp`, `macos-test-client-cpp` |
| vcpkg binaries | Package set, runner image and ABI hashes | The vcpkg actions |
| ccache | Job, compiler, CMake template and vcpkg ABI hashes | The CMake consumer jobs |

### Bazel Downloads

The `bazel-fetch` actions cache the archives in the `content_addressable` part of Bazel's
repository cache, and leave out the extracted repositories beside it, which are larger and
rebuilt per job. A dependency change misses the exact key, and restores the newest cache for the
same OS and Bazel version, so the fetch downloads only the archives that changed. Bazel updates
the mtime of each archive it reads, so the fetch step then drops the archives older than the
fetch, which keeps the cache from growing. Bazelisk's download of Bazel itself is cached apart.

### Third-Party C++ Libraries

The conformance testees use protobuf's JSON support, which compiles protobuf, abseil and zlib
twice, once for the protoc plugin that generates the well-known types. The `bazel-disk-cache`
action keeps a Bazel disk cache of those libraries, keyed on a hash of their `aquery` actions,
which changes with their versions, the build flags and, on Windows, the MSVC paths.
`update-caches` saves it on Linux and `windows-test-client-cpp` on Windows, and the C++, C-nano,
benchmark and doc example jobs restore it. Without it, compiling these libraries is most of a C++
job's time.

### vcpkg

vcpkg names each archive in its binary cache after the ABI hash of the package, and rebuilds a
package whose archive is missing. The ABI hashes cover the inputs of a package's build,
including tools the runner image ships, such as the compiler, CMake and PowerShell. Most image
updates change none of them.

A job first restores the newest cache built on its own image, in a step of its own. Only if that
misses does it restore the newest cache for its packages from any image. A single restore step
would match a pull request's cache from another image first. So a job on a new image restores
the previous image's cache, and rebuilds only the packages whose ABI hashes changed, often none.
The saved cache is keyed on the image as well as the ABI hashes. During a gradual image rollout,
the jobs on the old and new images then each keep a cache, in place of replacing each other's.

Each package's `vcpkg_abi_info.txt` is logged in a collapsed group, so diffing two runs shows
why a package rebuilt.

### ccache

The CMake consumer jobs compile through ccache with `CCACHE_COMPILERCHECK=content`. ccache
checks each object against the compiler's contents, its arguments and the preprocessed source.
A job that misses its exact key restores the newest cache of the same job. A runner image that
updates CMake changes the vcpkg ABI hashes and so the key, and objects from the same compiler
still hit.

## Flakes

The merge queue turns any failed job into a new full run, so CI hardens what can fail for
reasons outside the change.

- **Downloads.** Bazel retries downloads for longer, and the download cache falls back to its
  newest version, as above. apt retries a failed package download in the CMake jobs.
- **API calls.** `merge-group-run` retries a failed run listing until its 15-minute deadline.
  The CI scripts call GitHub through `tools/ci/gh_cli.py`, which retries a failed call.
- **Conformance tests.** A flaky conformance test should not stop a pull request with an
  unrelated change from merging. So a failing conformance target runs up to three times, and
  other tests still fail on their first failure.

A known flaky test is marked `@flaky` in the client's `expected-failures.txt`, which lets it pass
or fail. A test that fails and then passes on a retry is an unknown flake. It leaves the run
green, so CI tells the maintainer, who then marks or fixes it:

1. The `ci` config writes Bazel's build events to `bazel-test-events.json`, and the conformance
   driver writes JUnit XML. After the tests, each job runs the `flaky-tests` action, which runs
   `tools/ci/flaky_tests.py report`. For each target whose build events mark it `FLAKY`, it
   reads the JUnit XML of the failed attempts. It annotates the run with the tests that failed,
   and lists them in the job summary. It uploads the same as a `flaky-tests-*` artifact, named
   after the job.
2. The `flaky-tests` workflow runs when a `ci` run completes. If the run has such artifacts, it
   comments on its pull request, mentioning the maintainer, which sends an email. The comment
   lists the flaky tests under each job, with a link to the job's log. It finds the
   pull request from the merge queue branch name, or from the pull request run itself. A fork's
   run names no pull request, so it looks the pull request up by the run's head commit, then
   takes the open pull request of that branch.
   A re-run of the same `ci` run edits that comment.

`flaky-tests` runs on `workflow_run`, as the token of a fork's pull request run cannot comment.
It runs the workflow file and the code of `main`, never the pull request's. The artifact of a
fork's run is untrusted, so it is read as data, with a size limit, and each field is kept inside
a code span, so it cannot mention anyone or add markdown.

## Changelog Hints

`changelog-hints` posts one comment listing the problems with a pull request's changelog
fragment, and edits it as the pull request changes. It runs on `pull_request_target` for the
same reason as `flaky-tests`, reads the pull request through the API, and runs none of its code.
A hint never fails the check, and the check is not required.

The hints check only the entries a pull request adds, so it may edit an earlier fragment. Once the
hints are fixed, the comment says so. A maintainer dismisses hints that do not apply with the
`changelog-checked` label. A failed run is a GitHub API failure, and re-running it is the fix.

## Documentation Site

`docs` publishes into the `gh-pages` branch, one directory per version. A push to `main`
refreshes `dev/`, and a `v*` tag builds `<version>/`. Later runs leave `<version>/` alone. A
re-run of the tag's workflow replaces it, as does `tools/release/publish-docs.py` by hand.
After each build, `doc/gen_docs_index.py` mirrors the newest release into `latest/`, and
regenerates the version switcher and the root redirect. Runs share one concurrency group and never
cancel each other, as a release moves a tag and `main` together and both push to `gh-pages`.

## Changing CI

- A CI config replaces a default in `.bazelrc` only when the default is a `common` line, and only
  from the user rc file. Bazel applies the `common` lines of every rc file before any `build`
  line, and reads the system rc file before `.bazelrc` and the user rc file after it.
- The jobs name their Bazel targets by hand, mostly a package's `:test` suite. A new test goes in
  its package's suite. A new suite goes in `//:test` and in a job.
- A new job goes in the `needs` of `all-checks-passed`. A new artifact goes in the list in
  `copy-artifacts`.
- A cache that later runs restore must be saved by `update-caches`, or for a daily job by the
  daily run.
- `pull_request_target` workflows run from the base branch, and `workflow_run` ones from `main`,
  so `changelog-hints` and `flaky-tests` cannot be tested by the pull request that changes them.
  Test them after merge.
- `post-merge` and `prune-caches` also run only after merge.
  `prune-caches` can be run by hand.
- The `report` job of `daily` runs only on `main`. Test it after merge with a manual run of
  `daily`.
- A Windows or macOS job, or one whose checks can wait a day, takes the condition of the other
  daily jobs.
- `flaky-tests` reports the flakes of a pull request or merge queue run. A daily run's flakes are
  in the job summaries only.
- `//tools/ci:test` tests the CI scripts, and runs in `test-build-scripts`.
- `//tools/deps:test` checks the dependency pins against `tools/deps/deps.toml`, and runs in
  `test-build-scripts`.
