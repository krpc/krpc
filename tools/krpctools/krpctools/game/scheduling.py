"""Choosing the work each game runs, when several games run the tests at once.

The tests are split into units: a test class, or a single slow test. Each game, driven by one
worker, needs a restart to change mod set, so the units are grouped by mod set. A worker takes
the longest unit of its game's mod set. Once that set has none left, the worker moves to the set
with the most work left per worker already on it, the set that would otherwise finish last.
"""

from __future__ import annotations

from collections.abc import Hashable, Iterable, Mapping
from dataclasses import dataclass

# The estimated duration of a test with no recorded duration, in seconds
DEFAULT_ESTIMATE = 10.0

# The estimated duration of a slow test with no recorded duration, in seconds
SLOW_ESTIMATE = 300.0


@dataclass(frozen=True)
class Test:
    """A collected test, as the scheduler sees it."""

    nodeid: str
    # The mods its class requires, sorted
    mods: tuple[str, ...] = ()
    # Whether the test is marked slow
    slow: bool = False


def scope(test: Test) -> str:
    """The unit a test belongs to: its class or module."""
    return test.nodeid.rsplit("::", 1)[0]


def estimate(test: Test, durations: Mapping[str, float]) -> float:
    """The estimated duration of a test, in seconds: its recorded duration, or a default."""
    recorded = durations.get(test.nodeid)
    if recorded is not None:
        return recorded
    return SLOW_ESTIMATE if test.slow else DEFAULT_ESTIMATE


@dataclass
class Unit:
    """Tests that run on one game, one after another."""

    scope: str
    mods: tuple[str, ...]
    estimate: float


def units(tests: Iterable[Test], durations: Mapping[str, float]) -> list[Unit]:
    """The units of the tests, in collection order."""
    found: dict[str, Unit] = {}
    for test in tests:
        key = scope(test)
        unit = found.get(key)
        if unit is None:
            found[key] = Unit(key, test.mods, estimate(test, durations))
        else:
            unit.estimate += estimate(test, durations)
    return list(found.values())


class Planner:
    """The units not yet started, and the mod set of each worker's game."""

    def __init__(self, pending: Iterable[Unit] = ()):
        self._pending: dict[tuple[str, ...], list[Unit]] = {}
        # The mod set of each worker's game, by worker
        self._workers: dict[Hashable, tuple[str, ...]] = {}
        self.add(pending)

    def add(self, pending: Iterable[Unit]):
        """Add units to run, such as those of a worker that crashed."""
        for unit in pending:
            self._pending.setdefault(unit.mods, []).append(unit)
        for queue in self._pending.values():
            # Longest first. The sort is stable, so equal estimates keep their order.
            queue.sort(key=lambda unit: -unit.estimate)

    def __len__(self):
        return sum(len(queue) for queue in self._pending.values())

    def remove(self, worker: Hashable):
        """Forget a worker that has stopped."""
        self._workers.pop(worker, None)

    def _remaining(self, mods: tuple[str, ...]) -> float:
        return sum(unit.estimate for unit in self._pending.get(mods, []))

    def _choose_mods(self, worker: Hashable) -> tuple[str, ...]:
        # The mod set with the most work left per worker on it, counting this worker. A tie
        # goes to the first set in sorted order, so the choice does not depend on dict order.
        def load(mods):
            others = sum(
                1
                for other, other_mods in self._workers.items()
                if other != worker and other_mods == mods
            )
            return self._remaining(mods) / (others + 1)

        candidates = sorted(mods for mods, queue in self._pending.items() if queue)
        return max(candidates, key=load)

    def next(self, worker: Hashable) -> Unit | None:
        """The unit the worker runs next, or None when no unit is left."""
        if not len(self):
            return None
        mods = self._workers.get(worker)
        if mods is None or not self._pending.get(mods):
            mods = self._choose_mods(worker)
            self._workers[worker] = mods
        queue = self._pending[mods]
        unit = queue.pop(0)
        if not queue:
            del self._pending[mods]
        return unit
