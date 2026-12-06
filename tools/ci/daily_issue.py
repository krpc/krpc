"""Tracks a failing daily run in an issue, so the failure reaches the maintainer.

A failed daily run opens an issue assigned to the maintainer, and each later
failed run comments on it. The first daily run that passes closes it. GitHub
emails the assignee for each of these.

Usage: daily_issue.py --repo OWNER/NAME --run ID --sha SHA --result RESULT

RESULT is the result of the daily run's ci job: success, failure or cancelled.
"""

import argparse
import json
import sys
from collections.abc import Callable
from dataclasses import dataclass

from daily_due import GATE
from gh_cli import BOT, MAINTAINER, gh, gh_create, gh_lines

# The first line of the issue's body, which finds it again
MARKER = "<!-- daily-failure -->"
TITLE = "Daily CI run failed"
LABELS = ["bug", "build"]

Gh = Callable[..., str]


@dataclass
class Job:
    """A job of the run that did not pass."""

    name: str
    conclusion: str
    url: str


def failed_jobs(repo: str, run_id: str, api: Gh = gh) -> list[Job]:
    """The jobs of ci in a daily run that failed or were cancelled."""
    jobs = gh_lines(
        "api",
        "--paginate",
        f"repos/{repo}/actions/runs/{run_id}/jobs",
        "--jq",
        ".jobs[] | {name, conclusion, html_url}",
        api=api,
    )
    # The jobs of a called workflow are named after the calling job, as in "ci / test-core"
    found = []
    for job in jobs:
        caller, _, name = job["name"].rpartition(" / ")
        if (
            caller == "ci"
            and name != GATE
            and job["conclusion"] in ("failure", "cancelled")
        ):
            found.append(Job(name, job["conclusion"], job["html_url"]))
    return found


def open_issue(repo: str, api: Gh = gh) -> int | None:
    """The number of the open issue that tracks the failure, or None."""
    issues = gh_lines(
        "api",
        "--paginate",
        f"repos/{repo}/issues?state=open&labels={','.join(LABELS)}&per_page=100",
        "--jq",
        ".[] | {number, body, login: .user.login}",
        api=api,
    )
    for issue in issues:
        if issue["login"] == BOT and (issue["body"] or "").startswith(MARKER):
            return issue["number"]
    return None


def run_line(repo: str, run_id: str, sha: str, outcome: str) -> str:
    """The sentence that links a daily run and its commit."""
    return (
        f"The [daily run](https://github.com/{repo}/actions/runs/{run_id}) "
        f"{outcome} on `main` at {sha[:9]}."
    )


def job_lines(jobs: list[Job]) -> str:
    """The list of the jobs that did not pass."""
    if not jobs:
        return "No job of ci failed.\n"
    lines = [
        f"- [{job.name}]({job.url})"
        + (" (cancelled)" if job.conclusion == "cancelled" else "")
        for job in jobs
    ]
    return "Jobs that did not pass:\n\n" + "\n".join(lines) + "\n"


def report(repo: str, run_id: str, sha: str, result: str, api: Gh = gh) -> str:
    """Open, comment on or close the issue for a daily run's result."""
    number = open_issue(repo, api)
    if result == "success":
        if number is None:
            return "passed, no open issue"
        path = f"repos/{repo}/issues/{number}"
        gh_create(
            f"{path}/comments", {"body": run_line(repo, run_id, sha, "passed")}, api=api
        )
        api(
            "api",
            "-X",
            "PATCH",
            path,
            "--input",
            "-",
            stdin=json.dumps({"state": "closed", "state_reason": "completed"}),
        )
        return f"passed, closed #{number}"
    body = (
        run_line(repo, run_id, sha, "failed")
        + "\n\n"
        + job_lines(failed_jobs(repo, run_id, api))
    )
    if number is not None:
        gh_create(f"repos/{repo}/issues/{number}/comments", {"body": body}, api=api)
        return f"failed, commented on #{number}"
    body = (
        f"{MARKER}\n{body}\n"
        "Each daily run that fails comments here, and the first one that passes "
        "closes this issue.\n"
    )
    created = json.loads(
        gh_create(
            f"repos/{repo}/issues",
            {"title": TITLE, "body": body, "labels": LABELS, "assignees": [MAINTAINER]},
            api=api,
        )
    )
    return f"failed, opened #{created['number']}"


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(
        description="Tracks a failing daily run in an issue."
    )
    parser.add_argument("--repo", required=True)
    parser.add_argument("--run", required=True)
    parser.add_argument("--sha", required=True)
    parser.add_argument(
        "--result", required=True, choices=["success", "failure", "cancelled"]
    )
    args = parser.parse_args(argv)
    print(report(args.repo, args.run, args.sha, args.result))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
