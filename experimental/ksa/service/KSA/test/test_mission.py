import math

import ksatest
from test_parachute import SITE, VEHICLES

DAY = 24 * 3600


class TestNoMission(ksatest.TestCase):
    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()

    def test_no_mission(self):
        vehicle = self.find_vehicle("Gemini7")
        self.assertIsNone(vehicle.mission)
        for zone in vehicle.habitat_zones:
            self.assertIsNone(zone.mission_supplies)
            self.assertEqual(
                len(zone.crew), zone.planned_kittens(self.ksa.MissionLeg.stay)
            )


class TestMission(ksatest.TestCase):
    """Launches the supply test vehicle with a plan of two days in low orbit."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        name = cls.conn.testing_tools.register_vehicle(str(VEHICLES / "MissionTest"))
        cls.vehicle = cls.ksa.launch_vehicle(name, SITE)
        cls.mission = cls.vehicle.mission
        (cls.zone,) = cls.vehicle.habitat_zones

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def tearDown(self):
        for seat in self.zone.seats:
            seat.kitten = None

    def free_kitten(self):
        for kitten in self.ksa.kittens.values():
            if (
                kitten.vehicle is None
                and not kitten.on_eva
                and not kitten.killed_in_action
            ):
                return kitten
        raise AssertionError("No free kitten")

    def test_plan(self):
        mission = self.mission
        self.assertIsNotNone(mission)
        self.assertEqual(self.ksa.MissionDestination.low_orbit, mission.destination)
        self.assertEqual(self.ksa.bodies["Earth"], mission.body)
        self.assertEqual(self.ksa.MissionArrival.orbit, mission.arrival)
        self.assertEqual(self.ksa.MissionTrip.return_, mission.trip)
        self.assertFalse(mission.custom)
        self.assertAlmostEqual(2 * DAY, mission.stay, delta=1)
        self.assertTrue(math.isnan(mission.arrival_ut))
        self.assertTrue(math.isnan(mission.departure_ut))
        self.assertTrue(math.isnan(mission.return_ut))

    def test_legs(self):
        mission = self.mission
        self.assertTrue(mission.feasible)
        self.assertAlmostEqual(2 * DAY, mission.stay_time, delta=1)
        self.assertAlmostEqual(
            mission.out_time + mission.stay_time + mission.back_time,
            mission.total_time,
            delta=1,
        )
        # Counted down from the launch
        elapsed = self.ksa.ut - self.vehicle.launch_time
        self.assertAlmostEqual(mission.total_time - elapsed, mission.time_left, delta=5)

    def test_unused_zone(self):
        supplies = self.zone.mission_supplies
        self.assertIsNotNone(supplies)
        self.assertEqual(self.ksa.MissionSupplyVerdict.unused, supplies.verdict)
        for leg in (
            self.ksa.MissionLeg.out,
            self.ksa.MissionLeg.stay,
            self.ksa.MissionLeg.back,
        ):
            self.assertEqual(0, self.zone.planned_kittens(leg))

    def test_supplies(self):
        self.zone.seats[0].kitten = self.free_kitten()
        self.assertEqual(1, self.zone.planned_kittens(self.ksa.MissionLeg.stay))
        supplies = self.zone.mission_supplies
        self.assertEqual(self.ksa.MissionSupplyVerdict.enough, supplies.verdict)
        self.assertEqual(0, supplies.short_by)
        self.assertAlmostEqual(self.mission.time_left, supplies.end, delta=5)
        # Breathable air on the launch pad
        self.assertEqual(math.inf, supplies.time_left(self.ksa.LifeSupportSupply.air))

        self.ksa.Debug.empty_resources(self.vehicle)
        ksatest.wait_until(
            lambda: supplies.verdict == self.ksa.MissionSupplyVerdict.short
        )
        first = supplies.first_supply
        self.assertIn(
            first, (self.ksa.LifeSupportSupply.water, self.ksa.LifeSupportSupply.food)
        )
        self.assertGreater(supplies.short_by, 0)
        self.assertAlmostEqual(
            supplies.end - supplies.time_left(first), supplies.short_by, delta=5
        )
        self.ksa.Debug.fill_resources(self.vehicle)


class TestMissionSteps(ksatest.TestCase):
    """Launches the mission test vehicle, and edits its plan of two days in low orbit."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        name = cls.conn.testing_tools.register_vehicle(str(VEHICLES / "MissionTest"))
        cls.vehicle = cls.ksa.launch_vehicle(name, SITE)
        cls.mission = cls.vehicle.mission
        cls.earth = cls.ksa.bodies["Earth"]
        cls.moon = cls.ksa.bodies["Luna"]

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def tearDown(self):
        mission = self.mission
        mission.plan_from_launch()
        mission.return_to = self.earth
        mission.custom = False
        mission.stay = 2 * DAY
        mission.arrival = self.ksa.MissionArrival.orbit
        mission.trip = self.ksa.MissionTrip.return_
        mission.destination = self.ksa.MissionDestination.low_orbit
        mission.correct_automatically = False

    def kinds(self):
        return [step.kind for step in self.mission.steps]

    def test_steps(self):
        kind = self.ksa.MissionStepKind
        self.assertEqual([kind.launch, kind.stay, kind.land], self.kinds())
        self.assertFalse(self.mission.edited)
        launch, stay, land = self.mission.steps
        self.assertEqual([0, 1, 2], [launch.index, stay.index, land.index])
        for step in (launch, stay, land):
            self.assertEqual(self.earth, step.body)
            self.assertFalse(step.done)
            self.assertTrue(math.isnan(step.done_ut))
            self.assertEqual(0, step.wait)
        self.assertEqual(launch, self.mission.current_step)
        self.assertAlmostEqual(2 * DAY, stay.stay_length, delta=1)
        self.assertAlmostEqual(2 * DAY, stay.time, delta=1)
        self.assertEqual(self.ksa.MissionLeg.stay, stay.leg)
        # Earth has air, so the trip home ends with an aerobrake
        self.assertTrue(land.aerobrake)
        self.assertGreater(land.arrival_altitude, 0)
        self.assertGreater(stay.arrival_altitude, 0)

    def test_stay_length(self):
        stay = self.mission.steps[1]
        stay.stay_length = DAY
        self.assertAlmostEqual(DAY, stay.stay_length, delta=1)
        self.assertAlmostEqual(DAY, self.mission.stay_time, delta=1)
        self.assertTrue(self.mission.edited)
        stay.reset_stay_length()
        self.assertAlmostEqual(2 * DAY, stay.stay_length, delta=1)
        launch = self.mission.steps[0]
        with self.assertRaises(RuntimeError):
            _ = launch.stay_length
        with self.assertRaises(ValueError):
            stay.stay_length = -1

    def test_arrival_altitude(self):
        stay = self.mission.steps[1]
        default = stay.arrival_altitude
        stay.arrival_altitude = 200000
        self.assertEqual(200000, stay.arrival_altitude)
        stay.reset_arrival_altitude()
        self.assertEqual(default, stay.arrival_altitude)
        with self.assertRaises(ValueError):
            stay.arrival_altitude = -1

    def test_aerobrake(self):
        land = self.mission.steps[2]
        land.aerobrake = False
        self.assertFalse(land.aerobrake)
        land.aerobrake = True
        self.assertTrue(land.aerobrake)
        self.assertTrue(self.mission.edited)

    def test_quick_plan(self):
        kind = self.ksa.MissionStepKind
        mission = self.mission
        mission.body = self.moon
        self.assertEqual(self.ksa.MissionDestination.body, mission.destination)
        self.assertEqual(self.moon, mission.body)
        expected = [
            kind.launch,
            kind.transfer,
            kind.capture,
            kind.stay,
            kind.transfer,
            kind.land,
        ]
        self.assertEqual(expected, self.kinds())
        mission.arrival = self.ksa.MissionArrival.land
        self.assertEqual(self.ksa.MissionArrival.land, mission.arrival)
        self.assertIn(kind.land, self.kinds()[:-1])
        mission.trip = self.ksa.MissionTrip.one_way
        self.assertEqual(self.ksa.MissionTrip.one_way, mission.trip)
        self.assertEqual(1, self.kinds().count(kind.transfer))
        mission.destination = self.ksa.MissionDestination.low_orbit
        self.assertEqual([kind.launch, kind.stay], self.kinds())
        self.assertFalse(mission.edited)

    def test_custom(self):
        mission = self.mission
        total = mission.total_time
        mission.custom = True
        self.assertTrue(mission.custom)
        self.assertEqual([self.ksa.MissionStepKind.custom], self.kinds())
        self.assertAlmostEqual(total, mission.custom_length, delta=1)
        mission.custom_length = DAY
        self.assertAlmostEqual(DAY, mission.total_time, delta=1)
        with self.assertRaises(ValueError):
            mission.custom_length = -1
        mission.custom = False
        self.assertEqual(3, len(mission.steps))

    def test_stay(self):
        self.mission.stay = DAY
        self.assertAlmostEqual(DAY, self.mission.stay, delta=1)
        self.assertAlmostEqual(DAY, self.mission.stay_time, delta=1)
        with self.assertRaises(ValueError):
            self.mission.stay = math.nan

    def test_add_destination(self):
        kind = self.ksa.MissionStepKind
        last = self.mission.add_destination(self.moon, self.ksa.MissionArrival.orbit)
        self.assertTrue(self.mission.edited)
        self.assertEqual(kind.stay, last.kind)
        self.assertEqual(self.moon, last.body)
        # A low orbit plan has no trip home, so the visit goes at the end
        expected = [
            kind.launch,
            kind.stay,
            kind.land,
            kind.launch,
            kind.transfer,
            kind.capture,
            kind.stay,
        ]
        self.assertEqual(expected, self.kinds())
        self.assertEqual(6, last.index)
        transfer = self.mission.steps[4]
        self.assertGreater(transfer.time, 0)
        self.assertEqual(self.ksa.MissionLeg.out, transfer.leg)
        # The Moon has no air
        with self.assertRaises(RuntimeError):
            self.mission.steps[5].aerobrake = True
        transfer.remove()
        self.assertEqual([kind.launch, kind.stay, kind.land], self.kinds())

    def test_add_step(self):
        kind = self.ksa.MissionStepKind
        launch = self.mission.steps[0]
        step = self.mission.add_step(kind.stay, launch)
        self.assertEqual(1, step.index)
        self.assertEqual(kind.stay, step.kind)
        self.assertEqual(self.earth, step.body)
        self.assertEqual(4, len(self.mission.steps))
        step.remove()
        self.assertEqual(3, len(self.mission.steps))
        # In orbit, after the launch
        with self.assertRaises(RuntimeError):
            self.mission.add_step(kind.launch, launch)
        with self.assertRaises(RuntimeError):
            self.mission.add_step(kind.transfer)

    def test_return_to(self):
        kind = self.ksa.MissionStepKind
        self.assertEqual(self.earth, self.mission.return_to)
        self.mission.return_to = self.moon
        self.assertEqual(self.moon, self.mission.return_to)
        self.assertEqual(kind.transfer, self.mission.steps[2].kind)
        self.assertEqual(self.moon, self.mission.steps[-1].body)
        self.mission.return_to = self.earth
        self.assertEqual([kind.launch, kind.stay, kind.land], self.kinds())

    def test_start(self):
        mission = self.mission
        self.assertFalse(mission.planned_from_here)
        self.assertAlmostEqual(self.vehicle.launch_time, mission.start_ut, delta=1)
        ut = self.ksa.ut
        # A vehicle settling on the pad leaves the surface for a moment
        ksatest.wait_until(lambda: self.vehicle.situation == self.ksa.Situation.landed)
        mission.plan_from_here()
        self.assertTrue(mission.planned_from_here)
        self.assertAlmostEqual(ut, mission.start_ut, delta=5)
        mission.plan_from_launch()
        self.assertFalse(mission.planned_from_here)
        self.assertAlmostEqual(self.vehicle.launch_time, mission.start_ut, delta=1)

    def test_no_engines(self):
        launch = self.mission.steps[0]
        self.assertEqual(self.ksa.MissionDeltaVStatus.no_engines, launch.delta_v_status)
        self.assertGreater(launch.delta_v, 0)
        self.assertEqual(0, launch.twr)
        self.assertEqual(0, self.mission.delta_v_carried)
        self.assertEqual({}, self.mission.stage_delta_v)
        self.assertAlmostEqual(
            self.mission.delta_v, self.mission.delta_v_short, delta=1
        )

    def test_correct_automatically(self):
        self.assertFalse(self.mission.correct_automatically)
        self.mission.correct_automatically = True
        self.assertTrue(self.mission.correct_automatically)


class TestMissionDeltaV(ksatest.TestCase):
    """Plans a day in low orbit for the rocket on the launch pad."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        cls.vehicle = cls.ksa.active_vehicle
        cls.conn.testing_tools.add_mission(cls.vehicle)
        cls.mission = cls.vehicle.mission

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def test_steps(self):
        status = self.ksa.MissionDeltaVStatus
        launch, stay, land = self.mission.steps
        self.assertEqual(status.worked, launch.delta_v_status)
        # A launch from Earth into low orbit
        self.assertGreater(launch.delta_v, 8000)
        self.assertLess(launch.delta_v, 11000)
        margin = 1 + self.mission.delta_v_margin
        self.assertAlmostEqual(
            launch.delta_v * margin, launch.delta_v_with_margin, delta=1
        )
        self.assertGreater(launch.twr, 0)
        self.assertEqual(status.no_burn, stay.delta_v_status)
        self.assertEqual(0, stay.delta_v)
        self.assertTrue(math.isnan(stay.twr))
        self.assertEqual(status.aerobraked, land.delta_v_status)
        self.assertEqual(0, land.delta_v)

    def test_totals(self):
        steps = self.mission.steps
        self.assertAlmostEqual(0.1, self.mission.delta_v_margin, places=6)
        self.assertAlmostEqual(
            sum(step.delta_v_with_margin for step in steps),
            self.mission.delta_v,
            delta=1,
        )
        self.assertAlmostEqual(
            sum(step.delta_v_short for step in steps),
            self.mission.delta_v_short,
            delta=1,
        )
        self.assertGreater(self.mission.delta_v_carried, 0)

    def test_stages(self):
        delivered = self.mission.stage_delta_v
        vacuum = self.mission.stage_vacuum_delta_v
        self.assertTrue(vacuum)
        self.assertEqual(set(vacuum), set(delivered))
        sequences = {part.sequence for part in self.vehicle.parts}
        self.assertLessEqual(set(vacuum), sequences)
        self.assertAlmostEqual(
            self.mission.delta_v_carried, sum(delivered.values()), delta=1
        )
        # The launch fires in air, where the engines deliver less
        self.assertLess(sum(delivered.values()), sum(vacuum.values()))

    def test_set_delta_v(self):
        launch = self.mission.steps[0]
        try:
            launch.delta_v = 1000
            self.assertEqual(self.ksa.MissionDeltaVStatus.typed, launch.delta_v_status)
            self.assertAlmostEqual(1000, launch.delta_v, delta=1e-3)
            self.assertTrue(self.mission.edited)
            with self.assertRaises(ValueError):
                launch.delta_v = -1
        finally:
            launch.reset_delta_v()
        self.assertEqual(self.ksa.MissionDeltaVStatus.worked, launch.delta_v_status)


class TestMissionBurns(ksatest.TestCase):
    """Plans a day in low orbit for Gemini 7, from its orbit."""

    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        cls.vehicle = cls.find_vehicle("Gemini7")
        cls.conn.testing_tools.add_mission(cls.vehicle)
        cls.mission = cls.vehicle.mission
        cls.mission.plan_from_here()

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def tearDown(self):
        self.mission.discard_burns()
        self.mission.remove_burns()

    def mission_burns(self):
        return [burn for burn in self.vehicle.burns if burn.mission_step is not None]

    def test_steps(self):
        kind = self.ksa.MissionStepKind
        self.assertTrue(self.mission.planned_from_here)
        self.assertEqual([kind.stay, kind.land], [s.kind for s in self.mission.steps])

    def test_create_burns(self):
        status = self.mission.plan_burns()
        self.assertIn(
            status,
            (
                self.ksa.MissionBurnPlanStatus.complete,
                self.ksa.MissionBurnPlanStatus.stopped_at_land,
                self.ksa.MissionBurnPlanStatus.stopped_at_aerobrake,
            ),
        )
        count = self.mission.planned_burn_count
        self.assertGreater(count, 0)
        self.mission.create_burns()
        self.assertEqual(0, self.mission.planned_burn_count)
        burns = self.mission_burns()
        self.assertEqual(count, len(burns))
        steps = self.mission.steps
        for burn in burns:
            self.assertIn(burn.mission_step, steps)
        self.mission.remove_burns()
        self.assertEqual([], self.mission_burns())

    def test_discard_burns(self):
        self.mission.plan_burns()
        self.mission.discard_burns()
        self.assertEqual(0, self.mission.planned_burn_count)
        with self.assertRaises(RuntimeError):
            self.mission.create_burns()

    def test_on_ground(self):
        rocket = self.find_vehicle("Rocket")
        self.conn.testing_tools.add_mission(rocket)
        with self.assertRaises(RuntimeError):
            rocket.mission.plan_burns()
