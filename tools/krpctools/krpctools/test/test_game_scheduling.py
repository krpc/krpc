import unittest

from krpctools.game import scheduling
from krpctools.game.scheduling import Planner, Test, Unit


def _unit(name, estimate, mods=()):
    return Unit(name, tuple(mods), estimate)


def _run(planner, worker):
    unit = planner.next(worker)
    return None if unit is None else unit.scope


class TestUnits(unittest.TestCase):
    def test_class_is_one_unit(self):
        tests = [
            Test("a.py::A::test_1"),
            Test("a.py::A::test_2"),
            Test("a.py::B::test_1"),
        ]
        units = scheduling.units(tests, {})
        self.assertEqual(["a.py::A", "a.py::B"], [unit.scope for unit in units])
        self.assertEqual(2 * scheduling.DEFAULT_ESTIMATE, units[0].estimate)

    def test_slow_test_stays_with_its_class(self):
        tests = [
            Test("a.py::A::test_1", slow=True),
            Test("a.py::A::test_2"),
        ]
        units = scheduling.units(tests, {})
        self.assertEqual(["a.py::A"], [unit.scope for unit in units])
        self.assertEqual(
            scheduling.SLOW_ESTIMATE + scheduling.DEFAULT_ESTIMATE, units[0].estimate
        )

    def test_split_class_in_chunks(self):
        size = scheduling.CHUNK_SIZE
        tests = [Test("a.py::A::test_%d" % i, split=True) for i in range(size + 1)]
        units = scheduling.units(tests, {})
        self.assertEqual(["a.py::A[0]", "a.py::A[1]"], [unit.scope for unit in units])
        self.assertEqual(size * scheduling.DEFAULT_ESTIMATE, units[0].estimate)
        self.assertEqual(scheduling.DEFAULT_ESTIMATE, units[1].estimate)

    def test_slow_test_of_a_split_class_is_its_own_unit(self):
        tests = [
            Test("a.py::A::test_1", slow=True, split=True),
            Test("a.py::A::test_2", split=True),
        ]
        units = scheduling.units(tests, {})
        self.assertEqual(
            ["a.py::A::test_1", "a.py::A[0]"], [unit.scope for unit in units]
        )
        self.assertEqual(scheduling.SLOW_ESTIMATE, units[0].estimate)

    def test_recorded_durations(self):
        tests = [Test("a.py::A::test_1"), Test("a.py::A::test_2")]
        units = scheduling.units(tests, {"a.py::A::test_1": 7.0})
        self.assertEqual(7.0 + scheduling.DEFAULT_ESTIMATE, units[0].estimate)

    def test_unit_takes_mods(self):
        units = scheduling.units([Test("a.py::A::test", mods=("MechJeb2",))], {})
        self.assertEqual(("MechJeb2",), units[0].mods)


class TestPlanner(unittest.TestCase):
    def test_longest_first(self):
        planner = Planner([_unit("short", 1), _unit("long", 10), _unit("middle", 5)])
        self.assertEqual("long", _run(planner, "gw0"))
        self.assertEqual("middle", _run(planner, "gw0"))
        self.assertEqual("short", _run(planner, "gw0"))
        self.assertIsNone(_run(planner, "gw0"))

    def test_worker_keeps_its_mod_set(self):
        planner = Planner(
            [_unit("stock", 10), _unit("stock-2", 1), _unit("mod", 5, ["Mod"])]
        )
        self.assertEqual("stock", _run(planner, "gw0"))
        # The mod unit is longer, but would restart the game
        self.assertEqual("stock-2", _run(planner, "gw0"))
        self.assertEqual("mod", _run(planner, "gw0"))

    def test_workers_spread_by_work(self):
        planner = Planner(
            [_unit("stock-%d" % i, 10) for i in range(6)] + [_unit("mod", 15, ["Mod"])]
        )
        # 60 s of stock work against 15 s of mod work: the second worker shares the stock
        # work, and the third takes the mods
        self.assertEqual("stock-0", _run(planner, "gw0"))
        self.assertEqual("stock-1", _run(planner, "gw1"))
        self.assertEqual("mod", _run(planner, "gw2"))

    def test_finished_set_moves_to_most_loaded(self):
        planner = Planner(
            [
                _unit("a", 30, ["A"]),
                _unit("b-1", 10, ["B"]),
                _unit("b-2", 10, ["B"]),
                _unit("b-3", 10, ["B"]),
                _unit("c", 12, ["C"]),
            ]
        )
        self.assertEqual("a", _run(planner, "gw0"))
        self.assertEqual("b-1", _run(planner, "gw1"))
        # A is done. B has 20 s left, 10 s for each of two workers, and C has 12 s.
        self.assertEqual("c", _run(planner, "gw0"))
        self.assertEqual("b-2", _run(planner, "gw0"))

    def test_removed_worker_frees_its_set(self):
        planner = Planner([_unit("a-%d" % i, 10, ["A"]) for i in range(2)])
        self.assertEqual("a-0", _run(planner, "gw0"))
        planner.remove("gw0")
        planner.add([_unit("a-0", 10, ["A"])])
        self.assertEqual(2, len(planner))
        self.assertEqual({"a-0", "a-1"}, {_run(planner, "gw1"), _run(planner, "gw1")})
        self.assertEqual(0, len(planner))


if __name__ == "__main__":
    unittest.main()
