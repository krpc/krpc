import unittest

from krpctools.game.ksp import TestCase


class TestPartsFairing(TestCase):
    @classmethod
    def setUpClass(cls):
        parts = cls.launch("PartsFairing").parts
        cls.fairing = parts.with_name("fairingSize1")[0].fairing

    def test_jettison(self):
        self.assertFalse(self.fairing.jettisoned)
        self.fairing.jettison()
        self.assertTrue(self.fairing.jettisoned)


class TestPartsFairingProceduralFairings(TestCase):
    mods = ["ProceduralFairings"]

    @classmethod
    def setUpClass(cls):
        cls.parts = cls.launch("PartsFairingProceduralFairings").parts

    def test_fairing_parts(self):
        sides = self.parts.with_name("KzProcFairingSide1")
        self.assertEqual(2, len(sides))
        for side in sides:
            self.assertIsNotNone(side.fairing)
            self.assertEqual(side, side.fairing.part)
        base = self.parts.with_name("KzResizableFairingBase")[0]
        self.assertIsNone(base.fairing)

    def test_jettison(self):
        for side in self.parts.with_name("KzProcFairingSide1"):
            fairing = side.fairing
            self.assertFalse(fairing.jettisoned)
            # The mod decouples the side on a later frame
            fairing.jettison()
            self.wait_until(lambda f=fairing: f.jettisoned, timeout=5)
            fairing.jettison()
            self.assertTrue(fairing.jettisoned)


class TestPartsFairingProceduralFairingsUnstaged(TestCase):
    # The sides have the "Fairing Decoupler" option off, which hides their jettison
    # event in flight
    mods = ["ProceduralFairings"]

    @classmethod
    def setUpClass(cls):
        cls.parts = cls.launch("PartsFairingProceduralFairingsUnstaged").parts

    def test_jettisoned(self):
        sides = self.parts.with_name("KzProcFairingSide1")
        self.assertEqual(2, len(sides))
        for side in sides:
            self.assertFalse(side.fairing.jettisoned)

    def test_jettison_raises(self):
        for side in self.parts.with_name("KzProcFairingSide1"):
            fairing = side.fairing
            with self.assertRaises(RuntimeError) as cm:
                fairing.jettison()
            self.assertIn("The fairing has no decoupler", str(cm.exception))
            self.assertFalse(fairing.jettisoned)


if __name__ == "__main__":
    unittest.main()
