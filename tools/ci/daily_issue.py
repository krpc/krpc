"""Tracks a failing daily run in an issue, so the failure reaches the maintainer.

A failed daily run opens an issue assigned to the maintainer, and each later
failed run comments on it. The first daily run that passes closes it. GitHub
emails the assignee for each of these. A run whose only failures are jobs
GitHub found no runner for, as happens to macOS jobs, counts as a pass.

Usage: daily_issue.py --repo OWNER/NAME --run ID --sha SHA --result RESULT

RESULT is the result of the daily run's ci job, such as success, failure,
cancelled or abandoned. GitHub gives abandoned when it found no runner for a job.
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
# The annotation of a job GitHub cancelled for want of a runner
NO_RUNNER = "was not acquired by Runner"

Gh = Callable[..., str]


@dataclass
class Job:
    """A job of the run that did not pass."""

    name: str
    conclusion: str
    url: str
    no_runner: bool = False


def got_no_runner(repo: str, job: dict, api: Gh = gh) -> bool:
    """Whether GitHub cancelled the job as it found no runner for it."""
    if job["conclusion"] != "cancelled" or job["runner_name"]:
        return False
    # A job's id is also the id of its check run
    annotations = gh_lines(
        "api",
        f"repos/{repo}/check-runs/{job['id']}/annotations",
        "--jq",
        ".[] | {message}",
        api=api,
    )
    return any(NO_RUNNER in a["message"] for a in annotations)


def failed_jobs(repo: str, run_id: str, api: Gh = gh) -> list[Job]:
    """The jobs of ci in a daily run that failed or were cancelled."""
    jobs = gh_lines(
        "api",
        "--paginate",
        f"repos/{repo}/actions/runs/{run_id}/jobs",
        "--jq",
        ".jobs[] | {id, name, conclusion, html_url, runner_name}",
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
            found.append(
                Job(
                    name,
                    job["conclusion"],
                    job["html_url"],
                    got_no_runner(repo, job, api),
                )
            )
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
    lines = [f"- [{job.name}]({job.url}){job_note(job)}" for job in jobs]
    return "Jobs that did not pass:\n\n" + "\n".join(lines) + "\n"


def job_note(job: Job) -> str:
    """The note after a job that did not fail outright."""
    if job.no_runner:
        return " (no runner)"
    if job.conclusion == "cancelled":
        return " (cancelled)"
    return ""


def report(repo: str, run_id: str, sha: str, result: str, api: Gh = gh) -> str:
    """Open, comment on or close the issue for a daily run's result."""
    number = open_issue(repo, api)
    jobs = [] if result == "success" else failed_jobs(repo, run_id, api)
    # A job with no runner says nothing of the code, so its run counts as a pass
    if result == "success" or (jobs and all(job.no_runner for job in jobs)):
        if number is None:
            return "passed, no open issue"
        body = run_line(repo, run_id, sha, "passed")
        if jobs:
            body += " Jobs GitHub found no runner for did not run."
        path = f"repos/{repo}/issues/{number}"
        gh_create(f"{path}/comments", {"body": body}, api=api)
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
    body = run_line(repo, run_id, sha, "failed") + "\n\n" + job_lines(jobs)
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
    parser.add_argument("--result", required=True)
    args = parser.parse_args(argv)
    print(report(args.repo, args.run, args.sha, args.result))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
