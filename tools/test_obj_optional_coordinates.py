"""Regression cases for optional Wavefront OBJ coordinates."""
import tempfile
import unittest
from pathlib import Path
from verify_obj_mesh import inspect

BASE = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"

class OptionalCoordinateTests(unittest.TestCase):
    def check(self, obj, expected):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "asset.obj"
            path.write_text(obj, encoding="utf-8")
            errors = inspect(path)["errors"]
            self.assertEqual(bool(errors), expected, errors)

    def test_valid_homogeneous_weight(self):
        self.check(BASE.replace("v 0 0 0", "v 0 0 0 1"), False)

    def test_zero_weight_rejected(self):
        self.check(BASE.replace("v 0 0 0", "v 0 0 0 0"), True)

    def test_nan_weight_rejected(self):
        self.check(BASE.replace("v 0 0 0", "v 0 0 0 nan"), True)

    def test_nonfinite_optional_uv_rejected(self):
        self.check("vt 0 0 inf\n" + BASE, True)

    def test_valid_optional_uv(self):
        self.check("vt 0 0 0.5\n" + BASE, False)

if __name__ == "__main__":
    unittest.main()
