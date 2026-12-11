import unittest
from collections import defaultdict

from krpc.types import RemoteObject
from krpc.utils import snake_case
from krpctools.game.ksp import TestCase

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
    "Propellant": "Engine.Propellants needs flight",
    "ResourceDrain": "no test craft carries a drain valve",
    "Thruster": "Engine.Thrusters and RCS.Thrusters need flight",
}

# The number of objects of a class swept on each craft
OBJECTS_PER_CLASS = 3


class TestEditorPartClasses(TestCase):
    """Read every property of the part classes in the editor.

    Each read returns, or raises UnsupportedSceneException for a member that needs
    flight. InvalidOperationException is the error of a member whose mod is not
    installed, or whose part lacks what the member reads. Any other error, such as a
    NullReferenceException, means a member is open in the editor by mistake.
    """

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
        for craft in CRAFT:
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

    def test_every_class_swept(self):
        expected = set(self.getters) - self.bases - set(UNREACHED)
        self.assertEqual(set(), expected - self.swept)
        self.assertEqual(set(), set(UNREACHED) & self.swept)


if __name__ == "__main__":
    unittest.main()
