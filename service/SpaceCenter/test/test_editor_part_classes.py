import unittest
from collections import defaultdict

from krpc.types import RemoteObject
from krpc.utils import snake_case
from krpctools.game.ksp import Mixin, TestCase

# The stock test craft that carry the part classes
CRAFT = (
    "Parts",
    "PartsAntenna",
    "PartsCargoBay",
    "PartsControlSurface",
    "PartsDecoupler",
    "PartsDockingPort",
    "PartsEngine",
    "PartsEngineReverser",
    "PartsExperiment",
    "PartsExperimentScanner",
    "PartsFairing",
    "PartsHarvester",
    "PartsIntake",
    "PartsParachute",
    "PartsRadiator",
    "PartsRCS",
    "PartsReactionWheel",
    "PartsRobotic",
    "PartsSolarPanel",
    "PartsWheelsLegs",
)

# Classes with a part that are not part modules
NOT_PART_CLASSES = ("CrewMember", "Force", "Resource")

# Classes the sweep does not reach, and why
UNREACHED = {
    "ResourceDrain": "no test craft carries a drain valve",
}

# The number of objects of a class swept on each craft
OBJECTS_PER_CLASS = 3


class EditorSweep(Mixin):
    """Read every property of the part classes in the editor, on each of the craft.

    Each read returns, or raises UnsupportedSceneException for a member that needs
    flight. InvalidOperationException is the error of a member whose mod is not
    installed, or whose part lacks what the member reads. Any other error, such as a
    NullReferenceException, means a member is open in the editor by mistake.
    """

    craft: tuple[str, ...]

    @classmethod
    def setUpClass(cls):
        cls.new_save()
        conn = cls.connect()
        cls.allowed = (
            conn.krpc.UnsupportedSceneException,
            conn.krpc.InvalidOperationException,
        )
        cls.getters, cls.bases = cls.part_classes(conn)
        cls.failures = []
        cls.swept = set()
        for craft in cls.craft:
            cls.enter_editor("VAB", craft=craft)
            cls.sweep(craft, conn.space_center.editor.vessel.parts.all)

    @classmethod
    def tearDownClass(cls):
        cls.leave_editor()

    @staticmethod
    def part_classes(conn):
        """The properties of each class with a part, by class name. Also the names of
        the base classes, which the sweep reaches through their derived classes."""
        service = next(x for x in conn.krpc.services if x.name == "SpaceCenter")
        getters = {
            info.name: [
                x.name
                for x in info.properties
                if x.getter is not None and not x.getter.deprecated
            ]
            for info in service.classes
        }
        classes = {
            name
            for name, members in getters.items()
            if "Part" in members and name not in NOT_PART_CLASSES
        }
        classes |= {"Part", "Propellant"}
        bases = {x.base.name for x in service.classes if x.base is not None}
        return {name: getters[name] for name in classes}, bases

    @classmethod
    def sweep(cls, craft, parts):
        counts = defaultdict(int)
        pending = list(parts)
        seen = set()
        while pending:
            obj = pending.pop()
            name = obj._class_name
            if obj in seen or name not in cls.getters:
                continue
            seen.add(obj)
            if name != "Part":
                counts[name] += 1
                if counts[name] > OBJECTS_PER_CLASS:
                    continue
            cls.swept.add(name)
            for member in cls.getters[name]:
                try:
                    value = getattr(obj, snake_case(member))
                except cls.allowed:
                    pass
                except Exception as error:
                    cls.failures.append(
                        "%s: %s.%s raised %s: %s"
                        % (craft, name, member, type(error).__name__, error)
                    )
                else:
                    pending.extend(cls.objects_in(value))

    @classmethod
    def objects_in(cls, value):
        """The remote objects in a value, or in the items of a collection"""
        if isinstance(value, dict):
            return cls.objects_in(list(value.keys()) + list(value.values()))
        if isinstance(value, (list, tuple, set)):
            return [x for item in value for x in cls.objects_in(item)]
        if isinstance(value, RemoteObject):
            return [value]
        return []

    def test_reads_raise_only_scene_errors(self):
        self.assertEqual([], self.failures, "\n".join(self.failures))


class TestEditorPartClasses(EditorSweep, TestCase):
    craft = CRAFT

    def test_every_class_swept(self):
        expected = set(self.getters) - self.bases - set(UNREACHED)
        self.assertEqual(set(), expected - self.swept)
        self.assertEqual(set(), set(UNREACHED) & self.swept)


# The mod craft, which reach the classes through the mods' modules


class TestEditorPartClassesB9PartSwitch(EditorSweep, TestCase):
    mods = ["B9PartSwitch"]
    craft = ("PartsB9PartSwitch",)


class TestEditorPartClassesDMagic(EditorSweep, TestCase):
    mods = ["DMagic"]
    craft = ("PartsExperimentDMagic",)


class TestEditorPartClassesFirespitter(EditorSweep, TestCase):
    mods = ["Firespitter"]
    craft = ("PartsEngineReverserFirespitter",)


class TestEditorPartClassesKerbalActuators(EditorSweep, TestCase):
    mods = ["KerbalActuators"]
    craft = ("PartsEngineReverserKerbalActuators",)


class TestEditorPartClassesNearFutureSolar(EditorSweep, TestCase):
    mods = ["NearFutureSolar"]
    craft = ("PartsSolarPanelNearFutureSolar",)


class TestEditorPartClassesProceduralFairings(EditorSweep, TestCase):
    mods = ["ProceduralFairings"]
    craft = ("PartsFairingProceduralFairings",)


class TestEditorPartClassesRealAntennas(EditorSweep, TestCase):
    mods = ["RealAntennas"]
    craft = ("PartsAntennaRealAntennas",)


class TestEditorPartClassesRealChute(EditorSweep, TestCase):
    mods = ["RealChute"]
    craft = ("PartsRealChute",)


class TestEditorPartClassesRealFuels(EditorSweep, TestCase):
    mods = ["RealFuels", "RealFuels-Stock"]
    craft = ("PartsEngine", "PartsRealFuels")


class TestEditorPartClassesTweakScale(EditorSweep, TestCase):
    mods = ["TweakScaleRescaled"]
    craft = ("PartsTweakScale",)


if __name__ == "__main__":
    unittest.main()
