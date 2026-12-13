from __future__ import annotations

import unittest
from typing import TYPE_CHECKING

from krpctools.game.geometry import cross, distance, dot, norm
from krpctools.game.ksp import Mixin, TestCase
from service.SpaceCenter.test.editor_craft import EditorCraft

if TYPE_CHECKING:
    from krpc.ksp.spacecenter import Control, Parts, Vessel


class RCSTestBase(Mixin):
    vessel: Vessel | None
    control: Control
    parts: Parts

    # Keyed by language-independent internal part name (part.name); the inline
    # comment is the English title (part.title) for readability.
    rcs_data = {
        "linearRcs": {  # Place-Anywhere 7 Linear RCS Port
            "propellants": {"MonoPropellant": 1},
            "max_vac_thrust": 2000,
            "msl_isp": 100,
            "vac_isp": 240,
            "thrusters": 1,
        },
        "RCSBlock.v2": {  # RV-105 RCS Thruster Block
            "propellants": {"MonoPropellant": 1},
            "max_vac_thrust": 1000,
            "msl_isp": 100,
            "vac_isp": 240,
            # The craft uses the default Angled 4-horn variant. The mesh also
            # carries the Orthogonal 5-horn pool, which the variant leaves
            # inactive.
            "thrusters": 4,
        },
        "vernierEngine": {  # Vernor Engine
            "propellants": {"LiquidFuel": 9.0 / 11.0, "Oxidizer": 1},
            "max_vac_thrust": 12000,
            "msl_isp": 140,
            "vac_isp": 260,
            "thrusters": 1,
        },
    }

    @classmethod
    def add_rcs_data(cls, name, data):
        for k, v in data.items():
            cls.rcs_data[name][k] = v

    def get_rcs(self, name):
        return self.parts.with_name(name)[0].rcs

    def set_fuel_enabled(self, value):
        for r in self.vessel.resources.all:
            r.enabled = value
        self.wait()


class RCSTest(RCSTestBase):
    def assert_torque_almost_equal(self, expected, actual):
        # Available torque is a center-of-mass-dependent golden value that
        # drifts slightly between KSP versions and runs. Compare each axis with
        # a 2% relative tolerance plus a small absolute floor, so large kN*m
        # torques (e.g. the Vernor engine, ~4-7 kN*m) are not failed by sub-
        # percent drift while near-zero axes keep the original tight check.
        for axis, (exp, act) in enumerate(zip(expected, actual)):
            self.assertAlmostEqual(
                exp,
                act,
                delta=max(10, abs(exp) * 0.02),
                msg="torque %s not almost equal to %s (axis %d)"
                % (expected, actual, axis),
            )

    def check_properties(self, rcs):
        data = self.rcs_data[rcs.part.name]
        self.control.rcs = True
        self.wait()
        self.assertTrue(rcs.active)
        self.assertTrue(rcs.pitch_enabled)
        self.assertTrue(rcs.yaw_enabled)
        self.assertTrue(rcs.roll_enabled)
        self.assertTrue(rcs.forward_enabled)
        self.assertTrue(rcs.up_enabled)
        self.assertTrue(rcs.right_enabled)
        self.assert_torque_almost_equal(data["pos_torque"], rcs.available_torque[0])
        self.assert_torque_almost_equal(data["neg_torque"], rcs.available_torque[1])

        rcs.thrust_limit = 1
        self.assertAlmostEqual(data["max_thrust"], rcs.available_thrust, delta=1)
        self.assertAlmostEqual(data["max_thrust"], rcs.max_thrust, delta=1)
        self.assertEqual(data["max_vac_thrust"], rcs.max_vacuum_thrust)
        self.assertAlmostEqual(1.0, rcs.thrust_limit)

        rcs.thrust_limit = 0.25
        self.assertAlmostEqual(data["max_thrust"] * 0.25, rcs.available_thrust, delta=1)
        self.assertAlmostEqual(data["max_thrust"], rcs.max_thrust, delta=1)
        self.assertEqual(data["max_vac_thrust"], rcs.max_vacuum_thrust)
        self.assertAlmostEqual(0.25, rcs.thrust_limit)
        self.assert_torque_almost_equal(
            tuple(x * 0.25 for x in data["pos_torque"]), rcs.available_torque[0]
        )
        self.assert_torque_almost_equal(
            tuple(x * 0.25 for x in data["neg_torque"]), rcs.available_torque[1]
        )

        rcs.thrust_limit = 1

        self.assertEqual(data["thrusters"], len(rcs.thrusters))
        self.assertAlmostEqual(data["isp"], rcs.specific_impulse, places=1)
        self.assertEqual(data["vac_isp"], rcs.vacuum_specific_impulse)
        self.assertEqual(data["msl_isp"], rcs.kerbin_sea_level_specific_impulse)
        self.assertCountEqual(data["propellants"].keys(), rcs.propellants)
        self.assertAlmostEqual(data["propellants"], rcs.propellant_ratios, places=3)
        self.assertTrue(rcs.has_fuel)
        self.control.rcs = False
        self.wait()

    def test_rcs_single(self):
        rcs = self.get_rcs("linearRcs")
        self.check_properties(rcs)

    def test_rcs_block(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.check_properties(rcs)

    def test_vernor_engine(self):
        rcs = self.get_rcs("vernierEngine")
        self.check_properties(rcs)


class TestPartsRCS(RCSTestBase, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsRCS")
        cls.control = cls.vessel.control
        cls.parts = cls.vessel.parts

    def test_active_and_enabled(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        rcs.enabled = True
        self.wait()
        self.assertTrue(self.control.rcs)
        self.assertTrue(rcs.enabled)
        self.assertFalse(rcs.part.shielded)
        self.assertTrue(rcs.active)
        rcs.enabled = False
        self.wait()
        self.assertFalse(rcs.enabled)
        self.assertFalse(rcs.active)
        rcs.enabled = True
        self.wait()
        self.assertTrue(rcs.enabled)
        self.assertTrue(rcs.active)
        self.control.rcs = False
        self.wait()
        self.assertFalse(rcs.active)

    def test_enabled_properties(self):
        rcs = self.get_rcs("RCSBlock.v2")
        props = (
            "enabled",
            "pitch_enabled",
            "yaw_enabled",
            "roll_enabled",
            "forward_enabled",
            "up_enabled",
            "right_enabled",
        )
        for prop in props:
            for prop2 in props:
                self.assertTrue(getattr(rcs, prop2))
            setattr(rcs, prop, False)
            self.wait()
            for prop2 in props:
                if prop2 == prop:
                    self.assertFalse(getattr(rcs, prop2))
                else:
                    self.assertTrue(getattr(rcs, prop2))
            setattr(rcs, prop, True)
            self.wait()
            for prop2 in props:
                self.assertTrue(getattr(rcs, prop2))

    def test_input_override(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.assertFalse(rcs.input_override)
        # The getters return zero when the override is not active
        self.assertAlmostEqual((0, 0, 0), rcs.rotation_override)
        self.assertAlmostEqual((0, 0, 0), rcs.translation_override)

        rcs.input_override = True
        self.wait()
        self.assertTrue(rcs.input_override)

        # The rotation and translation demands round-trip
        for rotation in ((1, 0, 0), (0, -0.5, 0.5), (0, 0, 0)):
            rcs.rotation_override = rotation
            self.assertAlmostEqual(rotation, rcs.rotation_override)
        for translation in ((0, 1, 0), (-0.5, 0, 0.25), (0, 0, 0)):
            rcs.translation_override = translation
            self.assertAlmostEqual(translation, rcs.translation_override)
        # Commands are clamped to [-1, 1]
        rcs.rotation_override = (2, -2, 0)
        self.assertAlmostEqual((1, -1, 0), rcs.rotation_override)

        # Disabling releases the override
        rcs.input_override = False
        self.wait()
        self.assertFalse(rcs.input_override)
        self.assertAlmostEqual((0, 0, 0), rcs.rotation_override)
        self.assertAlmostEqual((0, 0, 0), rcs.translation_override)

    def test_thrusters_override_requires_harmony(self):
        self.assertFalse(self.connect().space_center.harmony_available)
        rcs = self.get_rcs("RCSBlock.v2")
        thruster = rcs.thrusters[0]
        for obj, name, value in (
            (rcs, "thrusters_override", True),
            (thruster, "thrust_level", 1),
        ):
            with self.assertRaisesRegex(RuntimeError, "Harmony is not available"):
                getattr(obj, name)
            with self.assertRaisesRegex(RuntimeError, "Harmony is not available"):
                setattr(obj, name, value)

    def test_input_override_released_on_disconnect(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.assertFalse(rcs.input_override)

        conn = self.connect(use_cached=False)
        parts = conn.space_center.active_vessel.parts
        other = parts.with_name("RCSBlock.v2")[0].rcs
        other.input_override = True
        other.rotation_override = (1, 0, 0)
        self.wait()
        self.assertTrue(rcs.input_override)
        conn.close()

        self.wait()
        self.assertFalse(rcs.input_override)
        self.assertAlmostEqual((0, 0, 0), rcs.rotation_override)

    def override(self, rcs, rotation=(0, 0, 0), translation=(0, 0, 0)):
        """Drive a block with the given demands, and wait for the game to
        allocate thrust to its nozzles."""
        self.control.rcs = True
        rcs.input_override = True
        rcs.rotation_override = rotation
        rcs.translation_override = translation
        self.wait(0.5)

    def check_override_matches_control(self, rcs, name, demand, rotation):
        """Drive an axis with the cooked control, then with the equivalent
        override demand, and compare what the block applies."""
        setattr(self.control, name, 1)
        self.wait(0.5)
        cooked = rcs.torque if rotation else rcs.force
        setattr(self.control, name, 0)
        self.wait(0.5)
        if rotation:
            self.override(rcs, rotation=demand)
        else:
            self.override(rcs, translation=demand)
        self.assertGreater(norm(cooked), 0)
        self.assertAlmostEqual(cooked, rcs.torque if rotation else rcs.force, delta=2)
        rcs.input_override = False
        self.wait(0.5)

    def test_translation_override_axes(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        try:
            for name, demand in (
                ("right", (1, 0, 0)),
                ("up", (0, 1, 0)),
                ("forward", (0, 0, 1)),
            ):
                self.check_override_matches_control(rcs, name, demand, False)
        finally:
            for name in ("right", "up", "forward"):
                setattr(self.control, name, 0)
            rcs.input_override = False

    def test_rotation_override_axes(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        try:
            for name, demand in (
                ("pitch", (1, 0, 0)),
                ("roll", (0, 1, 0)),
                ("yaw", (0, 0, 1)),
            ):
                self.check_override_matches_control(rcs, name, demand, True)
        finally:
            for name in ("pitch", "roll", "yaw"):
                setattr(self.control, name, 0)
            rcs.input_override = False

    def test_override_respects_the_axis_toggles(self):
        rcs = self.get_rcs("RCSBlock.v2")
        demands = (
            ("pitch", (1, 0, 0), (0, 0, 0)),
            ("roll", (0, 1, 0), (0, 0, 0)),
            ("yaw", (0, 0, 1), (0, 0, 0)),
            ("right", (0, 0, 0), (1, 0, 0)),
            ("up", (0, 0, 0), (0, 1, 0)),
            ("forward", (0, 0, 0), (0, 0, 1)),
        )
        try:
            for name, rotation, translation in demands:
                self.override(rcs, rotation=rotation, translation=translation)
                self.assertGreater(norm(rcs.force) + norm(rcs.torque), 0)
                setattr(rcs, f"{name}_enabled", False)
                self.wait(0.5)
                self.assertAlmostEqual((0, 0, 0), rcs.force, delta=1)
                self.assertAlmostEqual((0, 0, 0), rcs.torque, delta=1)
                wrench = rcs.override_wrench(rotation, translation)
                self.assertAlmostEqual((0, 0, 0), wrench.force, delta=1)
                self.assertAlmostEqual((0, 0, 0), wrench.torque, delta=1)
                setattr(rcs, f"{name}_enabled", True)
        finally:
            for name, _, _ in demands:
                setattr(rcs, f"{name}_enabled", True)
            rcs.input_override = False

    def test_force_and_torque(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        self.wait()
        self.assertAlmostEqual((0, 0, 0), rcs.force)
        self.assertAlmostEqual((0, 0, 0), rcs.torque)
        try:
            self.override(rcs, translation=(0, 0, 1))
            self.assertGreater(norm(rcs.force), 0)
        finally:
            rcs.input_override = False
        self.wait(0.5)
        self.assertAlmostEqual((0, 0, 0), rcs.force)
        self.assertAlmostEqual((0, 0, 0), rcs.torque)

    def test_force_and_torque_match_the_thrusters(self):
        rcs = self.get_rcs("RCSBlock.v2")
        frame = self.vessel.reference_frame
        try:
            self.override(rcs, rotation=(1, 0, 0), translation=(0, 0, 1))
            force = (0.0, 0.0, 0.0)
            torque = (0.0, 0.0, 0.0)
            for thruster in rcs.thrusters:
                thrust = thruster.thrust
                nozzle = tuple(x * thrust for x in thruster.thrust_direction(frame))
                position = thruster.thrust_position(frame)
                force = tuple(a + b for a, b in zip(force, nozzle))
                torque = tuple(a + b for a, b in zip(torque, cross(position, nozzle)))
            self.assertGreater(norm(force), 0)
            self.assertAlmostEqual(force, rcs.force, delta=1)
            self.assertAlmostEqual(torque, rcs.torque, delta=1)
        finally:
            rcs.input_override = False

    def test_override_wrench_predicts_what_is_applied(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        self.wait()
        demands = (
            ((0, 0, 0), (0, 0, 1)),
            ((1, 0, 0), (0, 0, 0)),
            ((0, 0.5, 0), (0.5, 0, 0)),
        )
        try:
            for rotation, translation in demands:
                force, torque = rcs.override_wrench(rotation, translation)
                self.override(rcs, rotation=rotation, translation=translation)
                self.assertAlmostEqual(force, rcs.force, delta=1)
                self.assertAlmostEqual(torque, rcs.torque, delta=1)
        finally:
            rcs.input_override = False

    def test_override_wrench_force_lies_within_the_available_force(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        self.wait()
        positive, negative = rcs.available_force
        for unit in ((1, 0, 0), (0, 1, 0), (0, 0, 1)):
            for sign in (1, -1):
                translation = (sign * unit[0], sign * unit[1], sign * unit[2])
                force = rcs.override_wrench((0, 0, 0), translation).force
                for i in range(3):
                    self.assertLessEqual(force[i], positive[i] + 1)
                    self.assertGreaterEqual(force[i], negative[i] - 1)

    def lever_distance(self, thruster, frame):
        """The perpendicular distance from the center of mass to a nozzle's thrust
        line, which precision mode divides the nozzle's thrust by."""
        position = thruster.thrust_position(frame)
        direction = thruster.thrust_direction(frame)
        along = dot(position, direction)
        return norm(tuple(p - along * d for p, d in zip(position, direction)))

    def firing_translation(self, rcs):
        """A translation demand that fires the part. The cooked control axes reach the
        module through the same mapping, so the demand doubles as a control setting."""
        for demand in (
            (1, 0, 0),
            (-1, 0, 0),
            (0, 1, 0),
            (0, -1, 0),
            (0, 0, 1),
            (0, 0, -1),
        ):
            if norm(rcs.override_wrench((0, 0, 0), demand).force) > 0:
                return demand
        raise AssertionError("no translation demand fires the part")

    def set_translation(self, demand):
        self.control.right, self.control.up, self.control.forward = demand

    def test_precision_mode_weakens_the_cooked_control(self):
        rcs = self.get_rcs("linearRcs")
        self.control.rcs = True
        self.wait()
        lever = self.lever_distance(rcs.thrusters[0], self.vessel.reference_frame)
        # Below one meter the game does not divide, and the test is vacuous
        self.assertGreater(lever, 1)
        demand = self.firing_translation(rcs)
        try:
            self.set_translation(demand)
            self.wait(0.5)
            full = rcs.force
            self.assertGreater(norm(full), 0)
            self.control.precision_mode = True
            self.wait(0.5)
            self.assertAlmostEqual(tuple(x / lever for x in full), rcs.force, delta=2)
        finally:
            self.control.precision_mode = False
            self.set_translation((0, 0, 0))
            self.wait()

    def test_precision_mode_leaves_the_override_alone(self):
        rcs = self.get_rcs("linearRcs")
        self.control.rcs = True
        self.wait()
        demand = self.firing_translation(rcs)
        try:
            self.override(rcs, translation=demand)
            full = rcs.force
            self.assertGreater(norm(full), 0)
            rcs.input_override = False
            self.wait(0.5)
            # Install the override while precision mode is on
            self.control.precision_mode = True
            self.override(rcs, translation=demand)
            self.assertAlmostEqual(full, rcs.force, delta=2)
            self.assertAlmostEqual(
                rcs.override_wrench((0, 0, 0), demand).force, rcs.force, delta=2
            )
        finally:
            self.control.precision_mode = False
            rcs.input_override = False
            self.wait()

    def test_releasing_the_override_restores_precision_mode(self):
        rcs = self.get_rcs("linearRcs")
        self.control.rcs = True
        self.wait()
        lever = self.lever_distance(rcs.thrusters[0], self.vessel.reference_frame)
        self.assertGreater(lever, 1)
        demand = self.firing_translation(rcs)
        try:
            self.override(rcs, translation=demand)
            full = rcs.force
            self.assertGreater(norm(full), 0)
            self.control.precision_mode = True
            self.wait(0.5)
            rcs.input_override = False
            self.wait(0.5)
            # The same demand through the cooked control is weakened again
            self.set_translation(demand)
            self.wait(0.5)
            self.assertAlmostEqual(tuple(x / lever for x in full), rcs.force, delta=2)
        finally:
            self.control.precision_mode = False
            self.set_translation((0, 0, 0))
            rcs.input_override = False
            self.wait()

    def test_precision_mode_scales_available_force_and_torque(self):
        rcs = self.get_rcs("linearRcs")
        self.control.rcs = True
        self.wait()
        lever = self.lever_distance(rcs.thrusters[0], self.vessel.reference_frame)
        self.assertGreater(lever, 1)
        force = rcs.available_force
        torque = rcs.available_torque
        vessel_torque = self.vessel.available_rcs_torque
        try:
            self.control.precision_mode = True
            for expected, actual in zip(force, rcs.available_force):
                self.assertAlmostEqual(
                    tuple(x / lever for x in expected), actual, delta=2
                )
            for expected, actual in zip(torque, rcs.available_torque):
                self.assertAlmostEqual(
                    tuple(x / lever for x in expected), actual, delta=2
                )
            self.assertLess(
                norm(self.vessel.available_rcs_torque[0]), norm(vessel_torque[0])
            )
            # An overridden block is exempt, so its available force comes back
            rcs.input_override = True
            for expected, actual in zip(force, rcs.available_force):
                self.assertAlmostEqual(expected, actual, delta=2)
        finally:
            rcs.input_override = False
            self.control.precision_mode = False
            self.wait()

    def test_thruster_thrust(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.control.rcs = True
        self.wait()
        for thruster in rcs.thrusters:
            self.assertEqual(0, thruster.thrust)
        try:
            self.override(rcs, translation=(0, 0, 1))
            thrusts = [thruster.thrust for thruster in rcs.thrusters]
            self.assertGreater(max(thrusts), 0)
            for thrust in thrusts:
                self.assertLessEqual(thrust, rcs.max_thrust + 1)
        finally:
            rcs.input_override = False
        self.wait(0.5)
        for thruster in rcs.thrusters:
            self.assertEqual(0, thruster.thrust)

    def test_thrusters_match_the_part_variant(self):
        """The RV-105 mesh carries the nozzles of every variant, and the game
        fires only the ones the chosen variant leaves active."""
        rcs = self.get_rcs("RCSBlock.v2")
        frame = self.vessel.reference_frame
        thrusters = rcs.thrusters
        self.assertEqual(4, len(thrusters))
        # The Angled 4-horn variant is balanced, so its directions cancel. The
        # Orthogonal pool adds a nozzle along the mount axis, which breaks that.
        total = (0.0, 0.0, 0.0)
        for thruster in thrusters:
            total = tuple(
                t + d for t, d in zip(total, thruster.thrust_direction(frame))
            )
        self.assertAlmostEqual((0, 0, 0), total, places=3)

    def test_has_fuel(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.assertTrue(rcs.has_fuel)

    def test_has_no_fuel(self):
        rcs = self.get_rcs("RCSBlock.v2")
        self.set_fuel_enabled(False)
        self.assertFalse(rcs.has_fuel)
        self.set_fuel_enabled(True)


class TestPartsRCSMSL(RCSTest, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsRCS")
        cls.control = cls.vessel.control
        cls.parts = cls.vessel.parts
        cls.add_rcs_data(
            "linearRcs",
            {
                "max_thrust": 842,
                "isp": 101,
                "pos_torque": (0, 153, 0),
                "neg_torque": (-534, 0, -1040),
            },
        )
        cls.add_rcs_data(
            "RCSBlock.v2",
            {
                "max_thrust": 420,
                "isp": 101,
                # The four nozzles are balanced, so each axis is symmetric
                "pos_torque": (446, 232, 379),
                "neg_torque": (-447, -232, -379),
            },
        )
        cls.add_rcs_data(
            "vernierEngine",
            {
                "max_thrust": 6503,
                "isp": 140.9,
                "pos_torque": (4032, 0, 0),
                "neg_torque": (0, -178, -4129),
            },
        )


class TestPartsRCSVacuum(RCSTest, TestCase):
    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsRCS")
        cls.set_circular_orbit("Kerbin", 250000)
        cls.control = cls.vessel.control
        cls.parts = cls.vessel.parts
        cls.add_rcs_data(
            "linearRcs",
            {
                "max_thrust": 2000,
                "isp": 240,
                "pos_torque": (0, 326, 0),
                "neg_torque": (-1212, 0, -2367),
            },
        )
        cls.add_rcs_data(
            "RCSBlock.v2",
            {
                "max_thrust": 1000,
                "isp": 240,
                "pos_torque": (996, 593, 916),
                "neg_torque": (-997, -594, -916),
            },
        )
        cls.add_rcs_data(
            "vernierEngine",
            {
                "max_thrust": 12000,
                "isp": 260,
                "pos_torque": (6931, 0, 0),
                "neg_torque": (0, 0, -6931),
            },
        )

    def test_input_override_attitude(self):
        """The override actually flies the vessel: a rotation demand spins it and
        a translation demand accelerates it, both burning monopropellant."""
        rcs = self.get_rcs("RCSBlock.v2")
        vessel = self.vessel
        body_frame = vessel.orbit.body.non_rotating_reference_frame

        def angular_speed():
            return norm(vessel.angular_velocity(body_frame))

        vessel.control.sas = False
        vessel.control.rcs = True
        rcs.enabled = True

        # A rotation demand spins the vessel up and consumes monopropellant.
        self.set_pitch_heading_roll(0, 90, 0)  # start still
        mono_before = vessel.resources.amount("MonoPropellant")
        rcs.input_override = True
        rcs.rotation_override = (0, 0, 1)  # yaw
        self.wait_until(
            lambda: angular_speed() > 0.1,
            timeout=20,
            message="the RCS override to rotate the vessel",
        )
        self.assertLess(vessel.resources.amount("MonoPropellant"), mono_before)
        rcs.rotation_override = (0, 0, 0)
        rcs.input_override = False

        # A translation demand changes the orbital velocity.
        self.set_pitch_heading_roll(0, 90, 0)  # start still
        velocity_before = vessel.velocity(body_frame)
        rcs.input_override = True
        rcs.translation_override = (0, 0, 1)  # forward
        self.wait_until(
            lambda: distance(vessel.velocity(body_frame), velocity_before) > 1,
            timeout=20,
            message="the RCS override to accelerate the vessel",
        )
        rcs.translation_override = (0, 0, 0)
        rcs.input_override = False
        self.set_pitch_heading_roll(0, 90, 0)  # leave the vessel at rest


class TestPartsRCSThrusters(RCSTestBase, TestCase):
    """The override of each thruster of a block, which kRPC patches the game for."""

    mods = ["Harmony"]

    @classmethod
    def setUpClass(cls):
        cls.vessel = cls.launch("PartsRCS")
        cls.set_circular_orbit("Kerbin", 250000)
        cls.control = cls.vessel.control
        cls.parts = cls.vessel.parts

    def setUp(self):
        self.control.sas = False
        self.control.rcs = True
        self.rcs = self.get_rcs("RCSBlock.v2")
        self.thrusters = self.rcs.thrusters
        self.max_thrust = self.rcs.available_thrust
        self.wait()

    def tearDown(self):
        self.rcs.thrusters_override = False
        self.rcs.input_override = False
        self.rcs.thrust_limit = 1
        self.control.precision_mode = False
        self.control.forward = 0
        self.set_pitch_heading_roll(0, 90, 0)  # leave the vessel at rest

    def fire(self, *levels):
        self.rcs.thrusters_override = True
        for thruster, level in zip(self.thrusters, levels, strict=True):
            thruster.thrust_level = level
        self.wait(0.5)

    def assert_thrusts(self, *levels):
        """Check each thruster's thrust, as a fraction of the maximum."""
        for level, thruster in zip(levels, self.thrusters, strict=True):
            self.assertAlmostEqual(level * self.max_thrust, thruster.thrust, delta=2)

    def test_available(self):
        self.assertTrue(self.connect().space_center.harmony_available)

    def test_properties(self):
        thruster = self.thrusters[0]
        self.assertFalse(self.rcs.thrusters_override)
        # Without the override a level is zero, and setting it has no effect
        thruster.thrust_level = 1
        self.assertEqual(0, thruster.thrust_level)
        self.rcs.thrusters_override = True
        self.assertTrue(self.rcs.thrusters_override)
        self.assertEqual(0, thruster.thrust_level)
        for value, expected in ((0.5, 0.5), (2, 1), (-1, 0)):
            thruster.thrust_level = value
            self.assertAlmostEqual(expected, thruster.thrust_level)
        self.assertEqual(0, self.thrusters[1].thrust_level)
        # Enabling it again keeps the levels, and a new override starts at zero
        thruster.thrust_level = 1
        self.rcs.thrusters_override = True
        self.assertEqual(1, thruster.thrust_level)
        self.rcs.thrusters_override = False
        self.assertEqual(0, thruster.thrust_level)
        self.rcs.thrusters_override = True
        self.assertEqual(0, thruster.thrust_level)

    def test_each_thruster_fires_alone(self):
        for i in range(4):
            levels = [1 if i == j else 0 for j in range(4)]
            self.fire(*levels)
            self.assert_thrusts(*levels)

    def test_levels(self):
        self.fire(1, 0.75, 0.5, 0.25)
        self.assert_thrusts(1, 0.75, 0.5, 0.25)
        self.rcs.thrust_limit = 0.5
        self.wait(0.5)
        self.assert_thrusts(0.5, 0.375, 0.25, 0.125)
        self.fire(0, 0, 0, 0)
        self.assert_thrusts(0, 0, 0, 0)

    def test_min_thrust_level(self):
        level = self.rcs.min_thrust_level
        self.assertAlmostEqual(0.05, level)
        self.fire(level - 0.01, level + 0.01, 0, 0)
        self.assert_thrusts(0, level + 0.01, 0, 0)

    def test_other_blocks_are_left_alone(self):
        other = self.get_rcs("linearRcs")
        demand = next(
            d
            for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1))
            if norm(other.override_wrench((0, 0, 0), d).force) > 0
        )
        self.fire(1, 0, 0, 0)
        self.assertEqual(0, other.thrusters[0].thrust)
        self.control.right, self.control.up, self.control.forward = demand
        try:
            self.wait(0.5)
            self.assertGreater(other.thrusters[0].thrust, 0)
            self.assert_thrusts(1, 0, 0, 0)
        finally:
            self.control.right, self.control.up, self.control.forward = (0, 0, 0)

    def test_bypasses_the_controls(self):
        self.fire(1, 0, 0, 0)
        self.control.forward = 1
        self.rcs.input_override = True
        self.rcs.translation_override = (0, 0, 1)
        self.control.precision_mode = True
        self.rcs.pitch_enabled = False
        try:
            self.wait(0.5)
            self.assert_thrusts(1, 0, 0, 0)
        finally:
            self.rcs.pitch_enabled = True

    def test_available_force_and_torque(self):
        """Precision mode and the axis toggles leave an overridden block's alone."""
        force = self.rcs.available_force
        torque = self.rcs.available_torque
        self.control.precision_mode = True
        self.rcs.pitch_enabled = False
        try:
            self.assertLess(self.rcs.available_torque[0][0], torque[0][0] / 2)
            self.rcs.thrusters_override = True
            for expected, actual in zip(force, self.rcs.available_force, strict=True):
                self.assertAlmostEqual(expected, actual, delta=2)
            for expected, actual in zip(torque, self.rcs.available_torque, strict=True):
                self.assertAlmostEqual(expected, actual, delta=2)
        finally:
            self.rcs.pitch_enabled = True

    def test_block_that_needs_no_fuel(self):
        module = next(
            m for m in self.rcs.part.modules if m.name.startswith("ModuleRCS")
        )
        field = next(f for f in module.field_list if f.name == "requiresFuel")
        field.bool_value = False
        try:
            self.fire(1, 0, 0, 0)
            thrusts = [thruster.thrust for thruster in self.thrusters]
            self.assertGreater(thrusts[0], 0)
            self.assertEqual([0, 0, 0], thrusts[1:])
        finally:
            field.bool_value = True

    def test_rcs_off(self):
        self.fire(1, 1, 1, 1)
        self.control.rcs = False
        self.wait(0.5)
        self.assert_thrusts(0, 0, 0, 0)

    def test_release_returns_to_the_controls(self):
        self.control.forward = 1
        self.wait(0.5)
        thrusts = [thruster.thrust for thruster in self.thrusters]
        self.assertGreater(max(thrusts), 0)
        self.fire(0, 0, 0, 0)
        self.assert_thrusts(0, 0, 0, 0)
        self.rcs.thrusters_override = False
        self.wait(0.5)
        for expected, thruster in zip(thrusts, self.thrusters, strict=True):
            self.assertAlmostEqual(expected, thruster.thrust, delta=2)

    def test_released_on_disconnect(self):
        conn = self.connect(use_cached=False)
        parts = conn.space_center.active_vessel.parts
        other = parts.with_name("RCSBlock.v2")[0].rcs
        other.thrusters_override = True
        other.thrusters[0].thrust_level = 1
        self.wait(0.5)
        self.assertTrue(self.rcs.thrusters_override)
        self.assert_thrusts(1, 0, 0, 0)
        conn.close()
        self.wait(0.5)
        self.assertFalse(self.rcs.thrusters_override)
        self.assert_thrusts(0, 0, 0, 0)

    def test_level_acts_in_the_tick_it_is_set(self):
        krpc = self.connect().krpc
        self.fire(0, 0, 0, 0)
        thruster = self.thrusters[0]
        krpc.hold_tick()
        try:
            thruster.thrust_level = 1
            krpc.next_tick()
            # The thrust read here is of the tick the level was set in
            self.assertAlmostEqual(self.max_thrust, thruster.thrust, delta=2)
            self.rcs.thrusters_override = False
            krpc.next_tick()
            self.assertEqual(0, thruster.thrust)
        finally:
            krpc.release_tick()

    def test_moves_the_vessel(self):
        """A thruster turns the vessel, and uses propellant only while it fires."""
        frame = self.vessel.orbit.body.non_rotating_reference_frame
        self.set_pitch_heading_roll(0, 90, 0)  # start still
        resources = self.vessel.resources
        self.fire(0, 0, 0, 0)
        before = resources.amount("MonoPropellant")
        for _ in range(20):
            for thruster in self.thrusters:
                _ = thruster.thrust_level
                _ = thruster.thrust
        self.assertEqual(before, resources.amount("MonoPropellant"))
        self.thrusters[0].thrust_level = 1
        self.wait_until(
            lambda: norm(self.vessel.angular_velocity(frame)) > 0.05,
            timeout=20,
            message="the thruster to rotate the vessel",
        )
        self.assertLess(resources.amount("MonoPropellant"), before)


class TestEngineThrusterLevel(TestCase):
    mods = ["Harmony"]

    def test_engine_thruster_has_no_level(self):
        vessel = self.launch("PartsEngine")
        thruster = vessel.parts.engines[0].thrusters[0]
        with self.assertRaisesRegex(RuntimeError, "part of an engine"):
            _ = thruster.thrust_level
        with self.assertRaisesRegex(RuntimeError, "part of an engine"):
            thruster.thrust_level = 1


class TestPartsRCSEditor(EditorCraft, RCSTestBase, TestCase):
    craft = "PartsRCS"
    vessel = None

    def test_design_members(self):
        rcs = self.get_rcs("RCSBlock.v2")
        data = self.rcs_data["RCSBlock.v2"]
        self.assertCountEqual(data["propellants"].keys(), rcs.propellants)
        self.assertAlmostEqual(data["propellants"], rcs.propellant_ratios, places=3)
        self.assert_flight_only(
            rcs, "active", "available_torque", "thrusters", "has_fuel"
        )


if __name__ == "__main__":
    unittest.main()
