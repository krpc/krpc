import tempfile
import unittest
from typing import Any

from krpctools.game import parallel


class Hook:
    def __init__(self):
        self.reports = []

    def pytest_collectreport(self, report):
        self.reports.append(report)


class Config:
    def __init__(self, workers):
        self.workers = workers
        self.hook = Hook()

    def getvalue(self, name):
        assert name == "tx"
        return ["popen"] * self.workers


class Gateway:
    def __init__(self, workerid):
        self.id = workerid


class Node:
    def __init__(self, workerid):
        self.gateway = Gateway(workerid)
        self.shutting_down = False
        self.sent = []

    def shutdown(self):
        self.shutting_down = True

    def send_runtest_some(self, indexes):
        self.sent.extend(indexes)


COLLECTION = [
    "test_a.py::TestA::test_1",
    "test_a.py::TestA::test_2",
    "test_a.py::TestA::test_3",
    "test_b.py::TestB::test_1",
    "test_b.py::TestB::test_2",
    "test_c.py::TestC::test_1",
]


class TestScheduling(unittest.TestCase):
    def setUp(self):
        directory = tempfile.mkdtemp()
        self.scheduling = parallel.Scheduling(Config(2), None, directory, {})
        # Stand-ins for xdist's WorkerController
        self.first: Any = Node("gw0")
        self.second: Any = Node("gw1")
        for node in (self.first, self.second):
            self.scheduling.add_node(node)
            self.scheduling.add_node_collection(node, COLLECTION)
        self.scheduling.schedule()

    def complete(self, node, index):
        self.scheduling.mark_test_complete(node, index)

    def test_crashed_worker_tests_go_to_the_others(self):
        # The first worker has class A, the second class B, and class C waits
        self.assertEqual([0, 1, 2], self.first.sent)
        self.assertEqual([3, 4], self.second.sent)
        crashitem = self.scheduling.remove_node(self.first)
        self.assertEqual(COLLECTION[0], crashitem)
        # The second worker takes the rest of class A once on its last test
        self.complete(self.second, 3)
        self.assertEqual([3, 4, 1, 2], self.second.sent)
        self.assertEqual([], self.scheduling.unrun)

    def test_crashed_worker_tests_go_to_a_worker_still_running(self):
        # The second worker takes class C, the last unit, with two tests left to run
        self.complete(self.second, 3)
        self.assertFalse(self.second.shutting_down)
        self.scheduling.remove_node(self.first)
        self.complete(self.second, 4)
        self.assertEqual([3, 4, 5, 1, 2], self.second.sent)
        self.assertEqual([], self.scheduling.unrun)

    def test_replacement_worker_runs_no_tests(self):
        self.scheduling.remove_node(self.first)
        replacement: Any = Node("gw2")
        self.scheduling.add_node(replacement)
        self.scheduling.add_node_collection(replacement, COLLECTION)
        self.scheduling.schedule()
        self.assertEqual([], replacement.sent)
        self.assertTrue(replacement.shutting_down)

    def test_tests_without_a_worker_are_unrun(self):
        # The second worker takes class C, then shuts down on its last test
        self.complete(self.second, 3)
        self.complete(self.second, 4)
        self.assertEqual([3, 4, 5], self.second.sent)
        self.assertTrue(self.second.shutting_down)
        self.scheduling.remove_node(self.first)
        self.assertEqual(COLLECTION[1:3], self.scheduling.unrun)
        self.assertTrue(self.scheduling.tests_finished)

    def test_tests_never_sent_are_unrun_when_every_worker_crashed(self):
        # Class C waits while both workers crash
        self.scheduling.remove_node(self.first)
        self.scheduling.remove_node(self.second)
        self.assertEqual(COLLECTION[1:3] + COLLECTION[4:6], self.scheduling.unrun)
        self.assertFalse(self.scheduling.has_pending)


class TestSchedulingStart(unittest.TestCase):
    def scheduling(self, collections):
        scheduling = parallel.Scheduling(
            Config(len(collections)), None, tempfile.mkdtemp(), {}
        )
        nodes: list[Any] = [Node("gw%d" % i) for i in range(len(collections))]
        for node, collection in zip(nodes, collections, strict=True):
            scheduling.add_node(node)
            scheduling.add_node_collection(node, collection)
        scheduling.schedule()
        return scheduling, nodes

    def test_worker_on_its_last_test_gets_the_next_unit(self):
        collection = ["test_a.py::TestA::test_1", "test_b.py::TestB::test_1"]
        _, (node,) = self.scheduling([collection])
        self.assertEqual([0, 1], node.sent)

    def test_replacement_before_the_collections_runs_no_tests(self):
        scheduling = parallel.Scheduling(Config(2), None, tempfile.mkdtemp(), {})
        first: Any = Node("gw0")
        replacement: Any = Node("gw2")
        scheduling.add_node(first)
        scheduling.add_node_collection(first, COLLECTION)
        # The second worker crashed before it sent its collection
        scheduling.add_node(replacement)
        scheduling.add_node_collection(replacement, COLLECTION)
        scheduling.schedule()
        self.assertEqual([], replacement.sent)
        self.assertTrue(replacement.shutting_down)
        self.assertEqual([0, 1, 2], first.sent)

    def test_different_collections_run_no_tests(self):
        scheduling, nodes = self.scheduling([COLLECTION, COLLECTION[:-1]])
        self.assertEqual([[], []], [node.sent for node in nodes])
        reports = scheduling.config.hook.reports
        self.assertEqual(["failed"], [report.outcome for report in reports])


if __name__ == "__main__":
    unittest.main()
