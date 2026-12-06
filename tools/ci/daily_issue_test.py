import json
import unittest

from daily_issue import MARKER, failed_jobs, main, report

REPO = "krpc/krpc"
SHA = "0123456789abcdef"


class FakeApi:
    """The GitHub CLI, answering from lists of issues and jobs, and recording posts."""

    def __init__(self, issues: list[dict], jobs: list[dict]):
        self.issues = issues
        self.jobs = jobs
        self.posts: list[tuple[str, dict]] = []
        self.patches: list[tuple[str, dict]] = []

    def __call__(self, *args, stdin=None, retry=True) -> str:
        assert args[0] == "api"
        if "-X" in args:
            assert stdin is not None
            self.patches.append((args[3], json.loads(stdin)))
            return "{}"
        path = next(a for a in args if a.startswith("repos/"))
        if stdin is not None:
            self.posts.append((path, json.loads(stdin)))
            return json.dumps({"number": 7})
        if path.endswith("/jobs"):
            return "\n".join(json.dumps(job) for job in self.jobs)
        return "\n".join(json.dumps(issue) for issue in self.issues)


def issue(number: int, body: str, login: str = "github-actions[bot]") -> dict:
    return {"number": number, "body": body, "login": login}


def job(name: str, conclusion: str) -> dict:
    return {
        "name": name,
        "conclusion": conclusion,
        "html_url": "https://job/" + name.replace(" / ", "/"),
    }


JOBS = [
    job("due", "success"),
    job("ci / linux-test-core", "success"),
    job("ci / windows-test-tools", "failure"),
    job("ci / windows-test-client-python", "cancelled"),
    job("ci / all-checks-passed", "failure"),
]


class FailedJobsTest(unittest.TestCase):
    def test_lists_the_failed_and_cancelled_jobs_of_ci(self):
        jobs = failed_jobs(REPO, "1", FakeApi([], JOBS))
        self.assertEqual(
            [(j.name, j.conclusion) for j in jobs],
            [
                ("windows-test-tools", "failure"),
                ("windows-test-client-python", "cancelled"),
            ],
        )


class ReportTest(unittest.TestCase):
    def test_a_failure_opens_an_issue(self):
        api = FakeApi([issue(3, "A bug report")], JOBS)
        self.assertEqual(report(REPO, "1", SHA, "failure", api), "failed, opened #7")
        [(path, fields)] = api.posts
        self.assertEqual(path, "repos/krpc/krpc/issues")
        self.assertEqual(fields["assignees"], ["djungelorm"])
        self.assertEqual(fields["labels"], ["bug", "build"])
        self.assertTrue(fields["body"].startswith(MARKER))
        self.assertIn("actions/runs/1", fields["body"])
        self.assertIn(SHA[:9], fields["body"])
        self.assertIn(
            "[windows-test-tools](https://job/ci/windows-test-tools)", fields["body"]
        )
        self.assertIn("windows-test-client-python) (cancelled)", fields["body"])
        self.assertNotIn("all-checks-passed", fields["body"])

    def test_a_failure_comments_on_the_open_issue(self):
        api = FakeApi([issue(3, "A bug report"), issue(5, MARKER + "\nfailed")], JOBS)
        self.assertEqual(
            report(REPO, "2", SHA, "failure", api), "failed, commented on #5"
        )
        [(path, fields)] = api.posts
        self.assertEqual(path, "repos/krpc/krpc/issues/5/comments")
        self.assertIn("actions/runs/2", fields["body"])
        self.assertIn("windows-test-tools", fields["body"])

    def test_an_issue_by_a_person_is_not_the_tracking_issue(self):
        api = FakeApi([issue(5, MARKER + "\nfailed", login="someone")], JOBS)
        self.assertEqual(report(REPO, "2", SHA, "cancelled", api), "failed, opened #7")

    def test_a_pass_closes_the_open_issue(self):
        api = FakeApi([issue(5, MARKER + "\nfailed")], [])
        self.assertEqual(report(REPO, "3", SHA, "success", api), "passed, closed #5")
        [(path, fields)] = api.posts
        self.assertEqual(path, "repos/krpc/krpc/issues/5/comments")
        self.assertIn("passed", fields["body"])
        self.assertEqual(
            api.patches,
            [
                (
                    "repos/krpc/krpc/issues/5",
                    {"state": "closed", "state_reason": "completed"},
                )
            ],
        )

    def test_a_pass_without_an_open_issue_posts_nothing(self):
        api = FakeApi([issue(3, "A bug report")], [])
        self.assertEqual(
            report(REPO, "3", SHA, "success", api), "passed, no open issue"
        )
        self.assertEqual((api.posts, api.patches), ([], []))


class MainTest(unittest.TestCase):
    def test_rejects_an_unknown_result(self):
        with self.assertRaises(SystemExit):
            main(["--repo", REPO, "--run", "1", "--sha", SHA, "--result", "skipped"])


if __name__ == "__main__":
    unittest.main()
