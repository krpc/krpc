import math

import ksatest


class TestDestinations(ksatest.TestCase):
    @classmethod
    def setUpClass(cls):
        super().setUpClass()
        cls.load_save()
        cls.vehicle = cls.find_vehicle("Rocket")

    def test_destinations(self):
        ksatest.wait_until(lambda: self.vehicle.destinations, timeout=30)
        destinations = self.vehicle.destinations
        earth = self.ksa.bodies["Earth"]
        for destination in destinations:
            self.assertTrue(destination.id)
            self.assertTrue(destination.name)
            self.assertEqual(earth, destination.body)
        # The most specific first, ending with the body
        body = destinations[-1]
        self.assertEqual(self.ksa.DestinationShape.body, body.shape)
        self.assertIsNone(body.parent)
        for destination in destinations[:-1]:
            self.assertIsNotNone(destination.parent)

    def test_visits(self):
        ksatest.wait_until(lambda: self.vehicle.destinations, timeout=30)
        for destination in self.vehicle.destinations:
            self.assertGreater(destination.visit_count, 0)
            self.assertLessEqual(destination.first_visit_ut, self.ksa.ut)
            self.assertLessEqual(destination.first_visit_ut, destination.last_visit_ut)
            self.assertIsNotNone(destination.first_vehicle)
            self.assertIsInstance(destination.first_crew, list)

    def test_vehicle_firsts(self):
        for vehicle in self.ksa.vehicles:
            for destination in vehicle.firsts:
                self.assertEqual(vehicle.name, destination.first_vehicle)

    def test_kitten_firsts(self):
        for kitten in self.ksa.kittens.values():
            for destination in kitten.firsts:
                ut = kitten.first_visit_ut(destination)
                self.assertFalse(math.isnan(ut))
                self.assertLessEqual(ut, self.ksa.ut)
        kitten = next(iter(self.ksa.kittens.values()))
        ksatest.wait_until(lambda: self.vehicle.destinations, timeout=30)
        unvisited = [
            destination
            for destination in self.vehicle.destinations
            if destination not in kitten.firsts
        ]
        for destination in unvisited:
            self.assertTrue(math.isnan(kitten.first_visit_ut(destination)))
