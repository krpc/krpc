import math

import ksatest


class TestResourceTransfer(ksatest.TestCase):
    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        cls.vehicle = cls.ksa.active_vehicle
        cls.transfer = cls.vehicle.resource_transfer
        cls.tanks = cls.vehicle.tanks

    @classmethod
    def tearDownClass(cls):
        cls.load_save()

    def tearDown(self):
        self.transfer.clear()
        self.transfer.kind = self.ksa.TransferKind.tanks
        self.transfer.resource = None
        self.transfer.amount_limit = math.inf

    def test_idle(self):
        self.assertEqual(self.ksa.TransferKind.tanks, self.transfer.kind)
        self.assertEqual([], self.transfer.from_tanks)
        self.assertEqual([], self.transfer.to_tanks)
        self.assertEqual([], self.transfer.from_batteries)
        self.assertEqual([], self.transfer.to_batteries)
        self.assertIsNone(self.transfer.resource)
        self.assertIsNone(self.transfer.mixture)
        self.assertEqual(math.inf, self.transfer.amount_limit)
        self.assertFalse(self.transfer.running)

    def test_sides(self):
        source, target = self.tanks[0], self.tanks[1]
        self.transfer.add_tank(source, self.ksa.TransferSide.from_)
        self.transfer.add_tank(target, self.ksa.TransferSide.to)
        self.assertEqual([source], self.transfer.from_tanks)
        self.assertEqual([target], self.transfer.to_tanks)
        self.assertEqual(self.ksa.TankTransferMode.out, source.transfer_mode)
        self.assertEqual(self.ksa.TankTransferMode.in_, target.transfer_mode)
        # A tank is on one side at a time
        self.transfer.add_tank(source, self.ksa.TransferSide.to)
        self.assertEqual([], self.transfer.from_tanks)
        self.assertEqual({source, target}, set(self.transfer.to_tanks))
        self.transfer.remove_tank(target)
        self.assertEqual([source], self.transfer.to_tanks)
        self.transfer.clear()
        self.assertEqual([], self.transfer.to_tanks)

    def test_batteries(self):
        batteries = self.vehicle.batteries
        if not batteries:
            self.skipTest("The vehicle has no battery")
        self.transfer.add_tank(self.tanks[0], self.ksa.TransferSide.from_)
        self.transfer.add_battery(batteries[0], self.ksa.TransferSide.to)
        self.assertEqual(self.ksa.TransferKind.batteries, self.transfer.kind)
        self.assertEqual([batteries[0]], self.transfer.to_batteries)
        self.transfer.remove_battery(batteries[0])
        self.assertEqual([], self.transfer.to_batteries)

    def test_tank_of_another_vehicle(self):
        other = next(v for v in self.ksa.vehicles if v != self.vehicle and v.tanks)
        with self.assertRaises(ValueError):
            self.transfer.add_tank(other.tanks[0], self.ksa.TransferSide.from_)

    def test_filter(self):
        resources = self.transfer.resources
        self.assertTrue(resources)
        self.transfer.resource = resources[0]
        self.assertEqual(resources[0], self.transfer.resource)
        self.assertIsNone(self.transfer.mixture)
        mixtures = self.transfer.mixtures
        if mixtures:
            self.transfer.mixture = mixtures[0]
            self.assertEqual(mixtures[0], self.transfer.mixture)
            self.assertIsNone(self.transfer.resource)
            self.transfer.mixture = None
            self.assertIsNone(self.transfer.mixture)
        with self.assertRaises(ValueError):
            self.transfer.resource = "Unobtainium"
        with self.assertRaises(ValueError):
            self.transfer.mixture = "Unobtainium"

    def test_amount_limit(self):
        self.transfer.amount_limit = 10
        self.assertEqual(10, self.transfer.amount_limit)
        self.transfer.amount_limit = math.inf
        self.assertEqual(math.inf, self.transfer.amount_limit)
        for value in (0, -1, math.nan):
            with self.subTest(value=value), self.assertRaises(ValueError):
                self.transfer.amount_limit = value

    def test_start_with_no_sides(self):
        with self.assertRaises(RuntimeError):
            self.transfer.start()
        self.assertFalse(self.transfer.running)

    def test_flow(self):
        # Burn for a moment so that the engines' tanks have room
        control = self.vehicle.control
        try:
            control.throttle = 1
            control.engine_on = True
            ksatest.wait_until(lambda: self.vehicle.thrust > 0, timeout=5)
            ut = self.ksa.ut
            ksatest.wait_until(lambda: self.ksa.ut > ut + 2)
        finally:
            control.engine_on = False
        ksatest.wait_until(lambda: self.vehicle.thrust == 0, timeout=5)
        tanks = sorted(self.tanks, key=lambda tank: tank.filled_fraction)
        target, source = tanks[0], tanks[-1]
        if not target.filled_fraction < source.filled_fraction:
            self.skipTest("No tank has room")
        self.transfer.add_tank(source, self.ksa.TransferSide.from_)
        self.transfer.add_tank(target, self.ksa.TransferSide.to)
        self.transfer.amount_limit = 5
        self.transfer.start()
        self.assertTrue(self.transfer.running)
        self.assertEqual(self.ksa.TransferBlock.none, self.transfer.block)
        ksatest.wait_until(lambda: not self.transfer.running, timeout=30)
        self.assertEqual(self.ksa.TransferBlock.amount_reached, self.transfer.block)
        self.assertAlmostEqual(5, self.transfer.moved, delta=1)
