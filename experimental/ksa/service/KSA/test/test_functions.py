import time

import ksatest

import krpc


class TestFunctions(ksatest.TestCase):
    """Server side functions over the KSA service."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        cls.orbit = cls.find_vehicle("Gemini7").orbit

    def test_run(self):
        orbit = self.orbit
        function = self.conn.compile(lambda: (orbit.apoapsis + orbit.periapsis) / 2)
        self.assertAlmostEqual(
            (orbit.apoapsis + orbit.periapsis) / 2, self.conn.run(function), delta=1
        )

    def test_stream(self):
        orbit = self.orbit
        stream = self.conn.add_stream(lambda: orbit.apoapsis - orbit.periapsis)
        try:
            self.assertAlmostEqual(orbit.apoapsis - orbit.periapsis, stream(), delta=1)
        finally:
            stream.remove()

    def test_event(self):
        ksa = self.ksa
        start = ksa.ut
        event = self.conn.add_event(lambda: ksa.ut > start + 0.5)
        with event.condition:
            self.assertTrue(event.wait(timeout=10))
        self.assertGreater(ksa.ut, start + 0.5)

    def test_run_waits_for_an_operation(self):
        ksa = self.ksa
        target = ksa.ut + 60

        def warp() -> float:
            ksa.warp_to(target)
            return ksa.ut

        self.assertAlmostEqual(target, self.conn.run(warp), delta=1)

    def test_run_waits_for_ticks(self):
        ksa = self.ksa

        def elapsed() -> float:
            start = ksa.ut
            krpc.wait_ticks(30)
            return ksa.ut - start

        self.assertGreater(self.conn.run(elapsed), 0)

    def test_run_waits_until_a_condition(self):
        ksa = self.ksa
        start = ksa.ut

        def later() -> float:
            krpc.wait_until(lambda: ksa.ut > start + 0.5, timeout_ticks=600)
            return ksa.ut

        self.assertGreater(self.conn.run(later), start + 0.5)

    def test_run_waits_inside_a_try_statement(self):
        ksa = self.ksa
        target = ksa.ut + 30

        def warp_then_time_out() -> str:
            message: str = ""
            try:
                ksa.warp_to(target)
                krpc.wait_until(lambda: False, timeout_ticks=5)
            except Exception as error:
                krpc.wait_ticks(1)
                message = error  # pyright: ignore[reportAssignmentType]
            finally:
                message = message + " at " + str(round(ksa.ut - target))
            return message

        self.assertEqual(
            "Timed out after 5 ticks waiting for the condition at 0",
            self.conn.run(warp_then_time_out),
        )

    def test_run_waits_inside_a_loop(self):
        ksa = self.ksa

        def times() -> list[float]:
            result: list[float] = []
            for _ in range(3):
                result.append(ksa.ut)
                krpc.wait_ticks(5)
            return result

        first, second, third = self.conn.run(times)
        self.assertLess(first, second)
        self.assertLess(second, third)

    def test_stream_waits(self):
        ksa = self.ksa

        def half_a_second_later() -> float:
            start = ksa.ut
            krpc.wait_until(lambda: ksa.ut > start + 0.5)
            return ksa.ut - start

        with self.conn.add_stream(half_a_second_later) as stream:
            for _ in range(3):
                self.assertAlmostEqual(0.5, stream(), delta=0.2)
                time.sleep(0.6)

    def test_event_waits(self):
        ksa = self.ksa
        target = ksa.ut + 1

        def later_than_target() -> bool:
            krpc.wait_ticks(10)
            return ksa.ut > target

        event = self.conn.add_event(later_than_target)
        try:
            with event.condition:
                self.assertTrue(event.wait(timeout=10))
            self.assertGreater(ksa.ut, target)
        finally:
            event.remove()

    def test_vehicle_equality(self):
        ksa = self.ksa
        vehicle = self.find_vehicle("Gemini7")
        function = self.conn.compile(
            lambda: [v.name for v in ksa.vehicles if v == vehicle]
        )
        self.assertEqual(["Gemini7"], self.conn.run(function))


class TestOperations(ksatest.TestCase):
    """Server side functions that wait for the operations of the KSA service, each of which
    completes in a later frame. The function reads the change right after the call."""

    def setUp(self):
        self.load_save()
        self.vehicle = self.find_vehicle("Gemini7")

    def test_setter(self):
        engine = self.vehicle.engines[0]
        active = engine.active

        def toggle() -> list[bool]:
            states: list[bool] = []
            for _ in range(2):
                engine.active = not engine.active
                states.append(engine.active)
            return states

        self.assertEqual([not active, active], self.conn.run(toggle))

    def test_returned_object(self):
        ksa = self.ksa
        vehicle = self.vehicle

        def plan() -> float:
            burn = vehicle.add_burn(ksa.ut + 900, prograde=20)
            burn.normal = 5
            return burn.prograde + burn.normal

        self.assertEqual(25, self.conn.run(plan))
        (burn,) = vehicle.burns
        self.assertEqual((20, 5), (burn.prograde, burn.normal))

    def test_object_as_the_result(self):
        ksa = self.ksa
        vehicle = self.vehicle
        copy = self.conn.run(lambda: ksa.Debug.duplicate_vehicle(vehicle, "Copy"))
        self.assertIsInstance(copy, ksa.Vehicle)
        self.assertEqual("Copy", copy.name)
        self.assertIn(copy, ksa.vehicles)

    def test_returned_list(self):
        ksa = self.ksa
        decoupler = self.vehicle.decouplers[0]

        def decouple() -> list[str]:
            before = len(ksa.vehicles)
            separated = decoupler.decouple()
            return [str(len(ksa.vehicles) - before)] + [v.name for v in separated]

        added, *names = self.conn.run(decouple)
        self.assertEqual("1", added)
        self.assertEqual(1, len(names))
        self.assertIn(names[0], [v.name for v in ksa.vehicles])

    def test_error(self):
        ksa = self.ksa
        vehicle = self.vehicle

        def plan() -> str:
            try:
                vehicle.add_burn(ksa.ut - 10)
                return "planned"
            except Exception as error:
                return "not planned: " + error  # pyright: ignore[reportOperatorIssue]

        self.assertEqual(
            "not planned: The time of the burn is not in the future",
            self.conn.run(plan),
        )

    def test_uncaught_error(self):
        ksa = self.ksa
        vehicle = self.vehicle

        def warp_then_plan() -> None:
            target = ksa.ut + 30
            ksa.warp_to(target)
            vehicle.add_burn(target)

        with self.assertRaisesRegex(ValueError, "not in the future"):
            self.conn.run(warp_then_plan)
        self.assertEqual([], vehicle.burns)
