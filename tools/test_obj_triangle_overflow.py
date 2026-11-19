"""Regression cases for overflowed triangle-area calculations."""
import tempfile
import unittest
from pathlib import Path
from tools.verify_obj_mesh import inspect


class OverflowTriangleTests(unittest.TestCase):
    def check(self, body):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "mesh.obj"
            path.write_text(body, encoding="utf-8")
            return inspect(path)

    def test_cross_product_overflow(self):
        result = self.check("v 0 0 0\nv 1e308 0 0\nv 0 1e308 0\nf 1 2 3\n")
        self.assertTrue(any("triangle area overflow" in e for e in result["errors"]))

    def test_squared_area_overflow(self):
        result = self.check("v 0 0 0\nv 1e100 0 0\nv 0 1e100 0\nf 1 2 3\n")
        self.assertTrue(any("triangle area overflow" in e for e in result["errors"]))

    def test_normal_triangle_still_valid(self):
        result = self.check("v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n")
        self.assertEqual([], result["errors"])
        self.assertEqual(1, result["triangles"])


if __name__ == "__main__":
    unittest.main()
