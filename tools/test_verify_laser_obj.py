"""Pure-Python regression tests: python3 -m unittest discover -s tools -p 'test_verify_laser_obj.py'"""
import tempfile
import unittest
from pathlib import Path
from verify_laser_obj import validate_obj

VALID = """v 0 0 0
v 1 0 0
v 0 1 0
vt 0 0
vt 1 0
vt 0 1
vn 0 0 1
usemtl Laser
f 1/1/1 2/2/1 3/3/1
"""


class ObjGateTests(unittest.TestCase):
    def check(self, content):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "model.obj"
            path.write_text(content, encoding="utf-8")
            return validate_obj(path, 1)

    def test_valid(self):
        self.assertEqual(self.check(VALID)["faces"], 1)

    def test_bad_uv_index(self):
        with self.assertRaisesRegex(ValueError, "invalid index"):
            self.check(VALID.replace("2/2/1", "2/9/1"))

    def test_missing_uv(self):
        with self.assertRaisesRegex(ValueError, "missing position/UV/normal"):
            self.check(VALID.replace("2/2/1", "2//1"))

    def test_nonfinite_vertex(self):
        with self.assertRaisesRegex(ValueError, "nonfinite"):
            self.check(VALID.replace("v 1 0 0", "v nan 0 0"))

    def test_collinear_triangle(self):
        with self.assertRaisesRegex(ValueError, "degenerate triangle"):
            self.check(VALID.replace("v 0 1 0", "v 2 0 0"))

    def test_repeated_position_corner(self):
        with self.assertRaisesRegex(ValueError, "degenerate triangle"):
            self.check(VALID.replace("3/3/1", "1/3/1"))

    def test_tiny_valid_triangle(self):
        tiny = VALID.replace("v 1 0 0", "v 0.00000001 0 0").replace("v 0 1 0", "v 0 0.00000001 0")
        self.assertEqual(self.check(tiny)["faces"], 1)

    def test_quad(self):
        with self.assertRaisesRegex(ValueError, "expected triangle"):
            self.check(VALID.replace("3/3/1\n", "3/3/1 1/1/1\n"))

    def test_face_count(self):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / "model.obj"
            path.write_text(VALID)
            with self.assertRaisesRegex(ValueError, "face count"):
                validate_obj(path, 8000)

    def test_face_before_material(self):
        with self.assertRaisesRegex(ValueError, "face without material"):
            self.check(VALID.replace("usemtl Laser\\n", ""))

    def test_late_material_does_not_retroactively_assign(self):
        with self.assertRaisesRegex(ValueError, "face without material"):
            self.check(VALID.replace("usemtl Laser\\n", "") + "usemtl Laser\\n")

    def test_unused_material_not_counted(self):
        self.assertEqual(self.check(VALID + "usemtl Unused\\n")["materials"], ["Laser"])


if __name__ == "__main__":
    unittest.main()
