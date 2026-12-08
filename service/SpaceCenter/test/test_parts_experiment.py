import unittest

from krpctools.game.ksp import TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft


class TestPartsExperiment(TestCase):
    # NOTE: part lookups here use the language-independent with_name/part.name.
    # The Experiment.title and ScienceSubject.title assertions below are KSP's
    # localized science strings (a separate domain from parts, with no neutral
    # identifier exposed), so they assume KSP is running in English. Left as-is,
    # consistent with the contract-title case in test_contracts.py.

    def setUp(self):
        self.launch("PartsExperiment", save="krpctest_career", always_load=True)
        self.sc = self.connect().space_center
        self.parts = self.sc.active_vessel.parts
        self.pod = self.parts.with_name("mk1pod.v2")[0].experiment
        self.goo = self.parts.with_name("GooExperiment")[0].experiment

    def test_experiments(self):
        self.assertCountEqual(
            ["crewReport", "crewReport", "mysteryGoo"],
            [x.name for x in self.parts.experiments],
        )

    def test_pod(self):
        self.assertEqual("crewReport", self.pod.name)
        self.assertEqual("Crew Report", self.pod.title)
        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)
        self.assertEqual(True, self.pod.available)
        self.assertEqual("LaunchPad", self.pod.biome)
        subject = self.pod.science_subject
        self.assertEqual("crewReport@KerbinSrfLandedLaunchPad", subject.id)
        self.assertAlmostEqual(0, subject.science)
        self.assertAlmostEqual(1.5, subject.science_cap)
        self.assertFalse(subject.is_complete)
        self.assertAlmostEqual(1.0, subject.data_scale)
        self.assertAlmostEqual(1.0, subject.scientific_value)
        self.assertAlmostEqual(0.3, subject.subject_value)
        self.assertEqual("Crew Report from LaunchPad", subject.title)

    def test_goo_container(self):
        self.assertEqual("mysteryGoo", self.goo.name)
        self.assertEqual("Mystery Goo\u2122 Observation", self.goo.title)
        self.assertFalse(self.goo.deployed)
        self.assertFalse(self.goo.rerunnable)
        self.assertFalse(self.goo.inoperable)
        self.assertFalse(self.goo.has_data)
        self.assertCountEqual([], self.goo.data)
        subject = self.goo.science_subject
        self.assertEqual("mysteryGoo@KerbinSrfLandedLaunchPad", subject.id)
        self.assertAlmostEqual(0, subject.science)
        self.assertAlmostEqual(3.9, subject.science_cap, places=4)
        self.assertFalse(subject.is_complete)
        self.assertAlmostEqual(1.0, subject.data_scale)
        self.assertAlmostEqual(1.0, subject.scientific_value)
        self.assertAlmostEqual(0.3, subject.subject_value)
        self.assertEqual("Mystery Goo\u2122 Observation from LaunchPad", subject.title)

    def test_run_and_dump_data(self):
        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

        self.pod.run()
        self.wait()

        self.assertTrue(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertTrue(self.pod.has_data)

        self.assertCountEqual([5], [x.data_amount for x in self.pod.data])
        self.assertCountEqual([1.5], [x.science_value for x in self.pod.data])
        self.assertCountEqual([1.5], [x.transmit_value for x in self.pod.data])

        self.pod.dump()
        self.wait()

        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

    def test_run_and_transmit_data(self):
        self.assertEqual(7, self.sc.science)

        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

        self.pod.run()
        self.wait()

        self.assertTrue(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertTrue(self.pod.has_data)

        self.assertCountEqual([5], [x.data_amount for x in self.pod.data])
        self.assertCountEqual([1.5], [x.science_value for x in self.pod.data])
        self.assertCountEqual([1.5], [x.transmit_value for x in self.pod.data])

        self.pod.transmit()
        self.wait()

        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

        self.assertEqual(7, self.sc.science)
        self.wait(5)
        self.assertEqual(8.5, self.sc.science)

    def test_run_twice_failure(self):
        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

        self.pod.run()
        self.wait()

        self.assertTrue(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertTrue(self.pod.has_data)

        self.assertRaises(RuntimeError, self.pod.run)

        self.pod.dump()
        self.wait()

        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

    def test_run_twice_success(self):
        self.assertFalse(self.pod.deployed)
        self.assertTrue(self.pod.rerunnable)
        self.assertFalse(self.pod.inoperable)
        self.assertFalse(self.pod.has_data)
        self.assertCountEqual([], self.pod.data)

        for _ in range(2):
            self.pod.run()
            self.wait()

            self.assertTrue(self.pod.deployed)
            self.assertTrue(self.pod.rerunnable)
            self.assertFalse(self.pod.inoperable)
            self.assertTrue(self.pod.has_data)

            self.pod.dump()
            self.wait()

            self.assertFalse(self.pod.deployed)
            self.assertTrue(self.pod.rerunnable)
            self.assertFalse(self.pod.inoperable)
            self.assertFalse(self.pod.has_data)
            self.assertCountEqual([], self.pod.data)

            self.pod.reset()
            self.wait()

            self.assertFalse(self.pod.deployed)
            self.assertTrue(self.pod.rerunnable)
            self.assertFalse(self.pod.inoperable)
            self.assertFalse(self.pod.has_data)
            self.assertCountEqual([], self.pod.data)


class TestPartsExperimentScanner(TestCase):
    # The scanning arm runs a ROC experiment, which has a definition for each
    # kind of ROC and none of its own
    @classmethod
    def setUpClass(cls):
        parts = cls.launch("PartsExperimentScanner").parts
        cls.scanner = parts.with_name("RobotArmScanner.S3")[0].experiment

    def test_name(self):
        self.assertEqual("ROCScience", self.scanner.name)

    def test_title_raises(self):
        with self.assertRaises(RuntimeError):
            self.scanner.title


class TestPartsExperimentEditor(EditorCraft, TestCase):
    craft = "PartsExperiment"

    def test_design_members(self):
        pod = self.parts.with_name("mk1pod.v2")[0].experiment
        goo = self.parts.with_name("GooExperiment")[0].experiment
        self.assertEqual("crewReport", pod.name)
        self.assertEqual("Crew Report", pod.title)
        self.assertTrue(pod.rerunnable)
        self.assertEqual("mysteryGoo", goo.name)
        self.assertFalse(goo.rerunnable)
        self.assert_flight_only(goo, "deployed", "has_data", "available", "biome")


if __name__ == "__main__":
    unittest.main()
