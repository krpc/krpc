#!/usr/bin/env python3
"""Sanity-checks the repository and environment before starting a release.

Read-only: performs no builds and publishes nothing.
"""

import os
import shutil
from pathlib import Path

import changelog
import crates
import lib
import maven
import mirror
import spacedock

# Reported as a failure if missing, as it creates the release
REQUIRED_GITHUB_SCOPES = ("repo",)

GREEN_BOLD = lib.GREEN + lib.BOLD
RED_BOLD = lib.RED + lib.BOLD


class Report:
    """The check report.

    One line per check, as against lib's error and warning, which report a step
    going wrong. A failure is the thing to spot when scanning a long report, so
    it is colored throughout rather than only on its marker.
    """

    def __init__(self):
        self.failures = 0

    def ok(self, message):
        print(f" {lib.GREEN}✓{lib.RESET} {message}")

    def warn(self, message):
        print(f" {lib.YELLOW}!{lib.RESET} {message}")

    def fail(self, message):
        print(f" {lib.RED}✗ {message}{lib.RESET}")
        self.failures += 1


def check_repository(report):
    lib.banner("Repository state")
    if lib.capture("git", "status", "--porcelain"):
        report.fail("working tree has uncommitted changes")
    else:
        report.ok("working tree is clean")

    # The commit to tag is the fold commit of the release preparation pull
    # request, below its version bump. It is checked out, often detached.
    # Reporting a failure rather than raising: a check that cannot be carried
    # out is one line of the report, not the end of it
    try:
        report.ok(f"HEAD is on {lib.on_release_branch()}")
    except lib.ReleaseError as exception:
        report.fail(f"{exception} (unpushed or missing commits)")

    if lib.succeeds("git", "rev-parse", "-q", "--verify", f"refs/tags/{lib.TAG}"):
        if lib.capture("git", "rev-parse", f"{lib.TAG}^{{commit}}") == lib.capture(
            "git", "rev-parse", "HEAD"
        ):
            report.ok(f"tag {lib.TAG} exists and points at HEAD")
        else:
            report.fail(f"tag {lib.TAG} exists but does not point at HEAD")
    else:
        report.ok(f"tag {lib.TAG} not created yet (30-tag.py will create it)")

    behind = [train for train in lib.TRAINS if lib.VERSIONS[train] != lib.VERSION]
    if behind:
        report.fail(
            f"{lib.TAG} releases every train, but {', '.join(behind)} "
            f"in config.bzl are not at {lib.VERSION}"
        )
    else:
        report.ok(f"every train in config.bzl is at {lib.VERSION}")


def check_changelogs(report):
    lib.banner("Changelog fold")
    paths = lib.unfolded_fragments()
    if paths:
        report.fail(
            f"{len(paths)} fragment(s) hold entries for {lib.TAG}; "
            f"fold them with 01-fold-changelogs.py"
        )
    else:
        report.ok(f"no fragment holds entries for {lib.TAG}")
    unreleased = lib.unreleased_changelogs()
    if unreleased:
        report.fail(f"still marked unreleased: {', '.join(unreleased)}")
    else:
        report.ok("no changelog is marked unreleased")
    if lib.released_changelogs():
        report.ok(f"the changelogs have {lib.TAG} sections")
    else:
        report.fail(
            f"no changelog has a {lib.TAG} section; check out the fold commit, "
            f"below the version bump"
        )

    # The component list is written out for the Bazel actions, which cannot
    # glob the tree
    found = {str(path.parent) for path in Path().glob("service/*/CHANGELOG.md")}
    found |= {str(path.parent) for path in Path().glob("client/*/CHANGELOG.md")}
    missing = sorted(found - set(changelog.COMPONENTS))
    if missing:
        report.fail(f"missing from changelog.COMPONENTS: {', '.join(missing)}")
    else:
        report.ok("changelog.COMPONENTS lists every service and client")

    lib.banner(
        f"Changelogs (a component with no user-facing changes has no "
        f"{lib.TAG} section and is omitted from the release notes)"
    )
    released = set(lib.released_changelogs())
    for path in lib.changelogs():
        if path in released:
            report.ok(path)
        else:
            print(
                f" - {path} has no {lib.TAG} section "
                f"(omitted; intentional if it has no user-facing changes)"
            )


def check_tools(report):
    lib.banner("Tools")
    for tool in ("bazel", "git", "gh"):
        if shutil.which(tool):
            report.ok(tool)
        else:
            report.fail(f"{tool} not found (required)")
    # Needed by the individual publish steps; missing ones only matter for the
    # steps that use them, so they warn rather than fail.
    for tool in (
        "twine",
        "dotnet",
        "luarocks",
        "aws",
        "gpg",
        "gpgconf",
        "cargo",
        "npm",
    ):
        if shutil.which(tool):
            report.ok(tool)
        else:
            report.warn(f"{tool} not found (needed by one of the publish steps)")
    if shutil.which("npm"):
        try:
            if not lib.npm_supports_staging():
                report.warn(
                    f"npm is older than {lib.NPM_MINIMUM}, "
                    f"which the npm step needs for npm stage"
                )
        except lib.ReleaseError as exception:
            report.warn(str(exception))
    # vcpkg lives at $VCPKG_ROOT/vcpkg rather than on PATH, so it is checked
    # separately; only the two vcpkg publish steps need it.
    root = os.environ.get("VCPKG_ROOT")
    if root and (Path(root) / "vcpkg").is_file():
        report.ok("vcpkg (VCPKG_ROOT)")
    else:
        report.warn("vcpkg not found (set VCPKG_ROOT for the vcpkg publish steps)")


def check_github(report, token):
    try:
        login, scopes = lib.github_user(token)
    except lib.ReleaseError as exception:
        report.fail(f"GITHUB_TOKEN: {exception}")
        return
    report.ok(f"GITHUB_TOKEN authenticates as {login}")
    if scopes is None:
        report.warn(
            "GITHUB_TOKEN does not report its scopes; check it can create releases"
        )
        return
    for scope in REQUIRED_GITHUB_SCOPES:
        if scope in scopes:
            report.ok(f"GITHUB_TOKEN has the {scope} scope")
        else:
            report.fail(
                f"GITHUB_TOKEN is missing the {scope} scope "
                f"(has {', '.join(sorted(scopes))})"
            )


def check_aws(report, credentials):
    if not shutil.which("aws"):
        report.warn("cannot check the AWS credentials without the aws command")
        return
    environment = lib.aws_environment(credentials)
    try:
        arn = lib.capture(
            "aws",
            "sts",
            "get-caller-identity",
            "--query",
            "Arn",
            "--output",
            "text",
            env=environment,
        )
    except lib.ReleaseError:
        report.fail("the AWS credentials were rejected")
        return
    report.ok(f"AWS credentials authenticate as {arn}")
    # A key allowed to write only under s3://krpc/lua/ cannot necessarily read
    # the bucket itself, so this failing does not mean the upload will
    if lib.succeeds("aws", "s3api", "head-bucket", "--bucket", "krpc", env=environment):
        report.ok("the AWS credentials can reach s3://krpc")
    else:
        report.warn(
            "the AWS credentials cannot read s3://krpc; "
            "check they may write s3://krpc/lua/"
        )


def check_mirrors(report):
    lib.banner("Client repositories")
    for repository in mirror.REPOSITORIES:
        try:
            if mirror.has_tag(repository):
                report.fail(f"krpc/{repository} already has the tag {lib.TAG}")
            else:
                report.ok(f"krpc/{repository} is reachable, and has no tag {lib.TAG}")
        except lib.ReleaseError as exception:
            report.fail(f"krpc/{repository}: {exception}")


def check_credentials(report):
    lib.banner("Credentials")
    credentials = lib.read_credentials_file()
    if credentials is None:
        report.fail(
            f"{lib.CREDENTIALS_FILE} not found "
            f"(copy {lib.CREDENTIALS_TEMPLATE} and fill it in)"
        )
        return
    report.ok(f"{lib.CREDENTIALS_FILE} found")
    for key in lib.CREDENTIAL_KEYS:
        if credentials.get(key):
            report.ok(f"{key} is set")
        else:
            report.fail(f"{key} is not set in {lib.CREDENTIALS_FILE}")

    # GitHub, luarocks.org, AWS, the Central Portal, crates.io, npm and
    # SpaceDock can all be asked whether a credential works without publishing
    # anything, so a bad one is a failure. PyPI and nuget.org offer no such
    # check: the only thing that exercises those keys is an upload, which
    # cannot be undone. They get a check of the format the services issue,
    # which catches a truncated or misplaced value but cannot tell whether the
    # key is live, so a surprise there is a warning.
    if credentials.get("GITHUB_TOKEN"):
        check_github(report, credentials["GITHUB_TOKEN"])

    for key in ("PYPI_TOKEN_KRPC", "PYPI_TOKEN_KRPCTOOLS"):
        if credentials.get(key) and not credentials[key].startswith("pypi-"):
            report.warn(
                f"{key} does not look like a PyPI token (they start with 'pypi-')"
            )
    if credentials.get("NUGET_API_KEY") and not credentials["NUGET_API_KEY"].startswith(
        "oy2"
    ):
        report.warn(
            "NUGET_API_KEY does not look like a nuget.org key (they start with 'oy2')"
        )

    if credentials.get("LUAROCKS_API_KEY"):
        if lib.luarocks_key_works(credentials["LUAROCKS_API_KEY"]):
            report.ok("LUAROCKS_API_KEY is accepted by luarocks.org")
        else:
            report.fail("LUAROCKS_API_KEY was rejected by luarocks.org")

    if credentials.get("AWS_ACCESS_KEY_ID") and credentials.get(
        "AWS_SECRET_ACCESS_KEY"
    ):
        check_aws(report, credentials)

    if all(credentials.get(key) for key in maven.CREDENTIAL_KEYS):
        check_maven(report, credentials)

    if credentials.get("CRATES_IO_TOKEN"):
        check_crates(report, credentials["CRATES_IO_TOKEN"])

    if credentials.get("NPM_TOKEN"):
        check_npm(report, credentials["NPM_TOKEN"])

    if credentials.get("SPACEDOCK_USERNAME") and credentials.get("SPACEDOCK_PASSWORD"):
        check_spacedock(report, credentials)


def check_spacedock(report, credentials):
    session = spacedock.Session()
    try:
        session.login(
            credentials["SPACEDOCK_USERNAME"], credentials["SPACEDOCK_PASSWORD"]
        )
    except lib.ReleaseError as exception:
        report.fail(f"SPACEDOCK_*: {exception}")
        return
    report.ok("SpaceDock accepts the SPACEDOCK_* login")


def check_crates(report, token):
    try:
        if crates.token_works(token):
            report.ok("CRATES_IO_TOKEN is accepted by crates.io")
        else:
            report.fail("CRATES_IO_TOKEN was rejected by crates.io")
        if crates.published():
            report.fail(f"{crates.PACKAGE} {lib.VERSION} is already on crates.io")
    except lib.ReleaseError as exception:
        report.fail(str(exception))


def check_npm(report, token):
    try:
        report.ok(f"NPM_TOKEN authenticates as {lib.npm_user(token)}")
        if lib.npm_published():
            report.fail(f"{lib.NPM_PACKAGE} {lib.VERSION} is already on npm")
    except lib.ReleaseError as exception:
        report.fail(str(exception))


def check_maven(report, credentials):
    try:
        if maven.published(credentials):
            report.fail(f"the Java client {lib.VERSION} is already on Maven Central")
        else:
            report.ok("the Central Portal accepts the MAVEN_CENTRAL_* token")
    except lib.ReleaseError as exception:
        report.fail(str(exception))

    if not (shutil.which("gpg") and shutil.which("gpgconf")):
        report.warn("cannot check MAVEN_GPG_KEY without gpg and gpgconf")
        return
    try:
        with maven.gpg(credentials) as (sign, fingerprint):
            maven.check_signing_key(sign, fingerprint)
    except lib.ReleaseError as exception:
        report.fail(f"MAVEN_GPG_KEY: {exception}")
        return
    report.ok(f"MAVEN_GPG_KEY signs with key {fingerprint}, on a key server")


def main():
    lib.banner(f"Releasing kRPC {lib.VERSION} (tag {lib.TAG})")
    report = Report()
    check_repository(report)
    check_changelogs(report)
    check_tools(report)
    check_mirrors(report)
    check_credentials(report)

    lib.banner("Result")
    if report.failures == 0:
        print(
            f"{GREEN_BOLD}All checks passed.{lib.RESET} "
            f"Next: tools/release/20-build-and-test.py"
        )
    else:
        print(f"{RED_BOLD}{report.failures} check(s) failed.{lib.RESET}")
        raise SystemExit(1)


if __name__ == "__main__":
    lib.main(main)
