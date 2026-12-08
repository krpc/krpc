from __future__ import annotations

from typing import TYPE_CHECKING

from krpctools.game.ksp import Mixin

if TYPE_CHECKING:
    from krpc.ksp.spacecenter import Parts


class EditorCraft(Mixin):
    """Load a test craft into the VAB, for the tests of its parts in the editor"""

    craft: str
    parts: Parts

    @classmethod
    def setUpClass(cls):
        cls.new_save()
        cls.enter_editor("VAB", craft=cls.craft)
        conn = cls.connect()
        cls.parts = conn.space_center.editor.vessel.parts
        cls.unsupported = conn.krpc.UnsupportedSceneException

    @classmethod
    def tearDownClass(cls):
        cls.leave_editor()

    def assert_flight_only(self, obj, *names):
        """Check that each property of an object raises an error in the editor"""
        for name in names:
            with self.subTest(member=name):
                self.assertRaises(self.unsupported, getattr, obj, name)

    def check_toggle(self, obj, name):
        """Flip a boolean property of an object, then set it back"""
        value = getattr(obj, name)
        try:
            setattr(obj, name, not value)
            self.assertEqual(not value, getattr(obj, name))
        finally:
            setattr(obj, name, value)
