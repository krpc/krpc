import json
import os
import shutil
import subprocess
import sys
import tempfile
import threading
import unittest
from unittest import mock

from krpctools.game import memory


class TestFitting(unittest.TestCase):
    def test_count_unchanged_when_it_fits(self):
        with mock.patch.object(memory, "available", return_value=60000):
            self.assertEqual((10, 60000), memory.fitting(10, {"": 4000}))

    def test_count_capped_by_memory(self):
        # (40000 - 4096) // 5000 = 7
        with mock.patch.object(memory, "available", return_value=40000):
            self.assertEqual(7, memory.fitting(10, {"": 3000, "MechJeb2": 5000})[0])

    def test_default_need(self):
        free = memory.RESERVE + 2 * memory.DEFAULT_GAME_MEMORY
        with mock.patch.object(memory, "available", return_value=free):
            self.assertEqual(2, memory.fitting(10, {})[0])

    def test_at_least_one_game(self):
        with mock.patch.object(memory, "available", return_value=1000):
            self.assertEqual(1, memory.fitting(10, {})[0])

    def test_unknown_memory(self):
        with mock.patch.object(memory, "available", return_value=None):
            self.assertEqual((10, None), memory.fitting(10, {}))


class TestNeed(unittest.TestCase):
    def test_by_mod_set(self):
        estimates = {"": 3700, "MechJeb2": 4200}
        self.assertEqual(4200, memory.need(estimates, ["MechJeb2"]))
        self.assertEqual(3700, memory.need(estimates, []))
        self.assertEqual(
            memory.DEFAULT_GAME_MEMORY, memory.need(estimates, ["RemoteTech"])
        )

    def test_largest(self):
        self.assertEqual(4200, memory.need({"": 3700, "MechJeb2": 4200}))

    def test_merge_keeps_larger(self):
        peaks = {"": 3000}
        memory.merge(peaks, {"": 2000, "MechJeb2": 4000})
        self.assertEqual({"": 3000, "MechJeb2": 4000}, peaks)


# A live process other than the test's own, standing in for another worker
OTHER = str(os.getppid())


@unittest.skipIf(sys.platform == "win32", "claims lock with fcntl")
class TestClaim(unittest.TestCase):
    def setUp(self):
        self.dir = tempfile.mkdtemp()
        self.path = os.path.join(self.dir, "claims.json")

    def tearDown(self):
        shutil.rmtree(self.dir, ignore_errors=True)

    def test_claim_released(self):
        free = memory.RESERVE + 5000
        with mock.patch.object(memory, "available", return_value=free):
            with memory.claim(self.path, 4000):
                pass
            # A second claim of the same size fits once the first is released
            with memory.claim(self.path, 4000):
                pass

    def test_waits_for_other_claims(self):
        free = memory.RESERVE + 5000
        released = threading.Event()
        order = []
        # A claim held by another worker, as written to the shared file
        with open(self.path, "w", encoding="ascii") as f:
            json.dump({OTHER: {"amount": 4000, "game": None}}, f)

        def release():
            released.wait()
            with open(self.path, "w", encoding="ascii") as f:
                f.write("{}")
            order.append("released")

        thread = threading.Thread(target=release)
        thread.start()
        sleeps = []

        def sleep(seconds):
            sleeps.append(seconds)
            released.set()
            thread.join()

        with (
            mock.patch.object(memory, "available", return_value=free),
            mock.patch.object(memory.time, "sleep", side_effect=sleep),
        ):
            with memory.claim(self.path, 4000):
                order.append("claimed")
        self.assertEqual(["released", "claimed"], order)
        self.assertEqual(1, len(sleeps))

    def test_times_out(self):
        with open(self.path, "w", encoding="ascii") as f:
            json.dump({OTHER: {"amount": 100000, "game": None}}, f)
        times = iter([0, 0, memory.WAIT_TIMEOUT + 1])
        with (
            mock.patch.object(memory, "available", return_value=10000),
            mock.patch.object(memory.time, "time", side_effect=lambda: next(times)),
            mock.patch.object(memory.time, "sleep"),
            self.assertRaises(RuntimeError),
        ):
            with memory.claim(self.path, 4000):
                pass

    def write_claims(self, claims):
        with open(self.path, "w", encoding="ascii") as f:
            json.dump(claims, f)

    def test_claim_of_a_dead_worker_dropped(self):
        process = subprocess.Popen([sys.executable, "-c", ""])
        process.wait()
        self.write_claims({str(process.pid): {"amount": 100000, "game": None}})
        with (
            mock.patch.object(memory, "available", return_value=memory.RESERVE + 5000),
            mock.patch.object(memory.time, "sleep", side_effect=AssertionError),
        ):
            with memory.claim(self.path, 4000):
                pass

    def test_memory_a_game_has_taken_counts_off_its_claim(self):
        self.write_claims({OTHER: {"amount": 4000, "game": 1}})
        with (
            mock.patch.object(memory, "available", return_value=memory.RESERVE + 5000),
            mock.patch.object(memory, "resident", return_value=3000),
            mock.patch.object(memory.time, "sleep", side_effect=AssertionError),
        ):
            with memory.claim(self.path, 4000) as started:
                started(os.getpid())
            with open(self.path, encoding="ascii") as f:
                self.assertEqual({OTHER: {"amount": 4000, "game": 1}}, json.load(f))


if __name__ == "__main__":
    unittest.main()
