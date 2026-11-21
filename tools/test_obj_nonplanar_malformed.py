"""Regression tests: malformed OBJ records must report findings, not crash."""
import tempfile
import unittest
from pathlib import Path
from check_obj_nonplanar import audit

VERTS = "v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\n"

class MalformedObjTests(unittest.TestCase):
    def check(self, source):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "model.obj"
            path.write_text(source, encoding="utf-8")
            return audit(path)

    def test_valid_planar_quad(self):
        self.assertEqual([], self.check(VERTS + "f 1 2 3 4\n"))

    def test_nonplanar_quad(self):
        self.assertEqual([(5, "nonplanar polygon")], self.check(VERTS.replace("v 0 1 0", "v 0 1 0.1") + "f 1 2 3 4\n"))

    def test_bad_face_token(self):
        self.assertEqual([(5, "invalid vertex index")], self.check(VERTS + "f 1 2 3 nope\n"))

    def test_missing_face_vertex(self):
        self.assertEqual([(5, "invalid vertex index")], self.check(VERTS + "f 1 2 3 /4\n"))

    def test_nonfinite_vertex(self):
        self.assertEqual([(4, "invalid vertex"), (5, "face references invalid vertex")], self.check(VERTS.replace("v 0 1 0", "v nan 1 0") + "f 1 2 3 4\n"))

    def test_nonnumeric_vertex(self):
        self.assertEqual([(4, "invalid vertex"), (5, "face references invalid vertex")], self.check(VERTS.replace("v 0 1 0", "v bad 1 0") + "f 1 2 3 4\n"))

if __name__ == "__main__":
    unittest.main()
