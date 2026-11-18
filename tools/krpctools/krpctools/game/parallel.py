"""Running the tests on several games at once, with pytest-xdist (``pytest -n N``).

Each xdist worker drives a game of its own: the first from the install, the others from
copies of it, each with its server at its own address. The scheduler hands each worker the
next unit from :mod:`krpctools.game.scheduling` when its game is about to go idle.

xdist sees only the tests' node IDs, so each worker writes the mods and markers of the tests it
collected to a file, which the scheduler reads once the collections are in.
"""

import json
import os
import shutil
import tempfile

import pytest
from xdist.report import report_collection_diff
from xdist.workermanage import parse_tx_spec_config

from . import memory, scheduling

# The keys of the values the controller and the workers pass in workerinput and workeroutput
TESTS_DIRECTORY = "krpctools_game_tests"
MEMORY_ESTIMATES = "krpctools_game_memory"
MEMORY_CLAIMS = "krpctools_game_claims"
MEMORY_PEAKS = "krpctools_game_peaks"
PREPARED = "krpctools_game_prepared"


def write_tests(directory, workerid, tests):
    """Write the tests a worker collected, as scheduling.Test objects, to the directory."""
    path = os.path.join(directory, workerid + ".json")
    partial = path + ".partial"
    with open(partial, "w", encoding="utf-8") as f:
        json.dump(
            [[test.nodeid, list(test.mods), test.slow] for test in tests],
            f,
        )
    os.replace(partial, path)


def read_tests(directory, workerid):
    """The tests the worker wrote to the directory, by node ID."""
    with open(os.path.join(directory, workerid + ".json"), encoding="utf-8") as f:
        return {
            nodeid: scheduling.Test(nodeid, tuple(mods), slow)
            for nodeid, mods, slow in json.load(f)
        }


class Scheduling:
    """An xdist scheduler that sends each worker the units a Planner chooses. It implements
    the scheduler protocol of xdist's DSession."""

    def __init__(self, config, log, directory, durations):
        self.config = config
        self.log = log.gamesched if log is not None else lambda *args: None
        self._directory = directory
        self._durations = durations
        # The number of workers xdist starts, each of which sends its collection
        self._expected = len(parse_tx_spec_config(config))
        self.collection = None
        self._collections = {}
        # The position of each test in the collection, by node ID
        self._positions = {}
        self._scopes = {}
        self._units = {}
        self.planner = scheduling.Planner()
        # The tests of each unit not yet sent to a worker, by scope
        self._waiting = {}
        # The tests sent to each worker, by scope, and whether each has completed
        self._assigned = {}
        # The workers xdist starts in place of those that crashed, which run no tests
        self._replacements = set()
        # The tests left without a worker to run them, once the last worker that could take
        # them crashed
        self.unrun = []

    @property
    def nodes(self):
        return list(self._assigned)

    @property
    def collection_is_completed(self):
        return len(self._collections) >= self._expected

    @property
    def tests_finished(self):
        # A worker on its last test has been sent its shutdown
        return (
            self.collection_is_completed
            and not self._waiting
            and all(self._pending(node) < 2 for node in self._assigned)
        )

    @property
    def has_pending(self):
        return bool(self._waiting) or any(
            self._pending(node) for node in self._assigned
        )

    def add_node(self, node):
        # A worker that crashed stays down, and the others take its tests. xdist starts a
        # replacement past the worker count, unless that is disabled, which also stops the
        # run.
        if int(node.gateway.id[2:]) >= self._expected:
            self._replacements.add(node)
        self._assigned[node] = {}

    def add_node_collection(self, node, collection):
        collection = list(collection)
        if self.collection is not None and collection != self.collection:
            first = next(iter(self._collections))
            self.log(
                report_collection_diff(
                    self.collection, collection, first.gateway.id, node.gateway.id
                )
            )
            return
        self._collections[node] = collection

    def mark_test_complete(self, node, item_index, duration=0):
        nodeid = self._collections[node][item_index]
        self._assigned[node][self._scopes[nodeid]][nodeid] = True
        self._reschedule(node)

    def mark_test_pending(self, item):
        raise NotImplementedError()

    def remove_pending_tests_from_node(self, node, indices):
        raise NotImplementedError()

    def schedule(self):
        if self.collection is None:
            if not self._same_collections():
                self.log("**Different tests collected, aborting run**")
                return
            self._load_tests()
        for node in self.nodes:
            self._reschedule(node)

    def _same_collections(self):
        # A worker that collected other tests fails the run, with the difference reported
        (first, collection), *others = self._collections.items()
        same = True
        for node, other in others:
            message = report_collection_diff(
                collection, other, first.gateway.id, node.gateway.id
            )
            if message:
                same = False
                self.log(message)
                self.config.hook.pytest_collectreport(
                    report=pytest.CollectReport(
                        node.gateway.id, "failed", message, result=[]
                    )
                )
        return same

    def _load_tests(self):
        node, collection = next(iter(self._collections.items()))
        try:
            known = read_tests(self._directory, node.gateway.id)
        except FileNotFoundError:
            known = {}
        tests = [known.get(nodeid) or scheduling.Test(nodeid) for nodeid in collection]
        self.collection = collection
        self._positions = {nodeid: i for i, nodeid in enumerate(collection)}
        self._scopes = {test.nodeid: scheduling.scope(test) for test in tests}
        for test in tests:
            self._waiting.setdefault(self._scopes[test.nodeid], []).append(test.nodeid)
        self._units = {
            unit.scope: unit for unit in scheduling.units(tests, self._durations)
        }
        self.planner.add(self._units.values())

    def _pending(self, node):
        return sum(
            not completed
            for tests in self._assigned[node].values()
            for completed in tests.values()
        )

    def _assign(self, node):
        unit = self.planner.next(node)
        assert unit is not None
        nodeids = self._waiting.pop(unit.scope)
        self._assigned[node][unit.scope] = dict.fromkeys(nodeids, False)
        node.send_runtest_some([self._positions[nodeid] for nodeid in nodeids])

    def _reschedule(self, node):
        # A unit is sent once the worker is on its last pending test, so that a game stays
        # free to take the longest unit left for as long as it can. The worker needs the next
        # test, or the shutdown, before it finishes the one it is on.
        if node.shutting_down:
            return
        if node in self._replacements:
            node.shutdown()
            return
        while self._waiting and self._pending(node) <= 1:
            self._assign(node)
        # A worker with tests queued stays up, to take those of a worker that crashes
        if not self._waiting and self._pending(node) <= 1:
            self.planner.remove(node)
            node.shutdown()

    def remove_node(self, node):
        workload = self._assigned.pop(node)
        self.planner.remove(node)
        self._replacements.discard(node)
        # The workers that can still take more tests
        takers = [
            other
            for other in self._assigned
            if other not in self._replacements and not other.shutting_down
        ]
        crashitem = None
        requeued = []
        for scope, tests in workload.items():
            pending = [nodeid for nodeid, completed in tests.items() if not completed]
            if crashitem is None and pending:
                # xdist reports the test the worker crashed in
                crashitem = pending.pop(0)
            if not pending:
                continue
            if not takers:
                self.unrun.extend(pending)
                continue
            self._waiting[scope] = pending
            requeued.append(self._units[scope])
        if not takers:
            # The tests never sent to a worker
            for pending in self._waiting.values():
                self.unrun.extend(pending)
            self._waiting.clear()
            self.unrun.sort(key=self._positions.__getitem__)
        if requeued:
            self.planner.add(requeued)
            for other in takers:
                self._reschedule(other)
        return crashitem


class Plugin:
    """The xdist hooks of the controller, registered only when the tests run with xdist."""

    def __init__(self, durations, estimates, peaks):
        self._durations = durations
        self._estimates = estimates
        self._peaks = peaks
        # Whether the controller prepared the game, or else each worker prepares its own
        self.prepared = False
        self._directory = tempfile.mkdtemp(prefix="krpctools-game-")
        self._scheduling = None

    def pytest_configure_node(self, node):
        node.workerinput[TESTS_DIRECTORY] = self._directory
        node.workerinput[PREPARED] = self.prepared
        node.workerinput[MEMORY_ESTIMATES] = self._estimates
        node.workerinput[MEMORY_CLAIMS] = os.path.join(self._directory, "claims.json")

    def pytest_testnodedown(self, node):
        # The peak memory of each worker's games, for the next run's estimates
        memory.merge(
            self._peaks, getattr(node, "workeroutput", {}).get(MEMORY_PEAKS, {})
        )

    @pytest.hookimpl(tryfirst=True)
    def pytest_xdist_make_scheduler(self, config, log):
        self._scheduling = Scheduling(config, log, self._directory, self._durations)
        return self._scheduling

    def _unrun(self):
        return self._scheduling.unrun if self._scheduling is not None else []

    def pytest_sessionfinish(self, session):
        # A test left without a worker fails the run
        if self._unrun() and session.exitstatus == pytest.ExitCode.OK:
            session.exitstatus = pytest.ExitCode.TESTS_FAILED

    def pytest_terminal_summary(self, terminalreporter):
        unrun = self._unrun()
        if unrun:
            terminalreporter.section("tests not run", red=True)
            terminalreporter.line(
                "The last workers that could take tests crashed, leaving these tests "
                "without a game:"
            )
            for nodeid in unrun:
                terminalreporter.line("  " + nodeid)

    def pytest_unconfigure(self):
        shutil.rmtree(self._directory, ignore_errors=True)
