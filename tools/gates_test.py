import unittest

import gates

CLEAN_BUILD = """\
Starting local Bazel server (8.4.2) and connecting to it...
INFO: Invocation ID: 0b6f0c3e-7d0e-4f43-9c1e-6a8f2b0d1e2f
INFO: Checking for file changes...
Computing main repo mapping:
Loading: 0 packages loaded
Analyzing: 2310 targets (812 packages loaded, 21040 targets configured)
    Fetching repository @@rules_dotnet++dotnet+dotnet_x86_64-unknown-linux-gnu; starting
INFO: Analyzed 2310 targets (1204 packages loaded, 40960 targets configured).
[1,024 / 4,096] 16 actions running
    Compiling client/cpp/src/client.cpp; 3s linux-sandbox
INFO: Found 2310 targets...
INFO: Elapsed time: 412.316s, Critical Path: 120.04s
INFO: 4096 processes: 1024 internal, 3072 linux-sandbox.
INFO: Build completed successfully, 4096 total actions
"""

TEST_LOG = """\
INFO: Build option --test_env has changed, discarding analysis cache.
//client/python:unit                                            PASSED in 1.2s
//core:test                                                     FAILED in 3.4s
  /home/user/.cache/bazel/core/test/test.log
//doc:spelling                                         (cached) PASSED in 9.0s
//tools/ci:ruff                                                 TIMEOUT in 60.0s

Executed 3 out of 4 tests: 2 tests pass and 2 fail locally.
"""


class TestUncleanLines(unittest.TestCase):
    def test_progress_is_clean(self):
        self.assertEqual(gates.unclean_lines(CLEAN_BUILD), [])

    def test_action_output(self):
        log = (
            CLEAN_BUILD
            + "INFO: From Compiling core/src/a.cs:\n"
            + "core/src/a.cs(3,1): warning CS0168: unused variable\n"
            + "    in method Foo\n"
        )
        self.assertEqual(
            gates.unclean_lines(log),
            [
                "INFO: From Compiling core/src/a.cs:",
                "core/src/a.cs(3,1): warning CS0168: unused variable",
                "    in method Foo",
            ],
        )

    def test_warning_and_debug(self):
        log = "WARNING: a target is deprecated\nDEBUG: a print from a rule\n"
        self.assertEqual(gates.unclean_lines(log), log.splitlines())

    def test_unknown_line(self):
        self.assertEqual(gates.unclean_lines("hello\n"), ["hello"])

    def test_indented_line_follows_its_progress_line(self):
        log = "WARNING: one\n    two\n[1 / 2] three\n    four\n"
        self.assertEqual(gates.unclean_lines(log), ["WARNING: one", "    two"])


class TestTestLog(unittest.TestCase):
    def test_summary(self):
        self.assertEqual(
            gates.test_summary(TEST_LOG),
            "Executed 3 out of 4 tests: 2 tests pass and 2 fail locally.",
        )

    def test_no_summary(self):
        self.assertIsNone(gates.test_summary("ERROR: build failed\n"))

    def test_failed_tests(self):
        self.assertEqual(
            [line.split()[0] for line in gates.failed_tests(TEST_LOG)],
            ["//core:test", "//tools/ci:ruff"],
        )


if __name__ == "__main__":
    unittest.main()
