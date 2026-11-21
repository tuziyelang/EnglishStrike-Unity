"""Regression tests for malformed OBJ position coordinates."""
import tempfile
import unittest
from pathlib import Path
from check_obj_integrity import audit


class InvalidVertexPositionTests(unittest.TestCase):
    def check(self, vertex, face):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "invalid.obj"
            path.write_text("v 0 0 0\nv " + vertex + "\nv 1 0 0\nvt 0 0\nvn 0 0 1\nf " + face + "\n")
            counts, uv, normals, corners, errors = audit(path, include_coverage=True)
            self.assertEqual((uv, normals, corners), (2, 2, 3))
            self.assertTrue(any("invalid vertex coordinates" in e for e in errors))
            self.assertTrue(any("face references invalid vertex" in e for e in errors))

    def test_nan(self):
        self.check("nan 0 0", "1/1/1 2/1/1 3/1/1")

    def test_short_vertex(self):
        self.check("0 0", "1/1/1 2/1/1 3/1/1")

    def test_negative_index(self):
        self.check("inf 0 0", "1/1/1 -2/1/1 3/1/1")


if __name__ == "__main__":
    unittest.main()
