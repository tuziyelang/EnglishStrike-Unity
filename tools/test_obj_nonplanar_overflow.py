"""Regression: finite OBJ coordinates can overflow during cross products."""
import tempfile
import unittest
from pathlib import Path
from check_obj_nonplanar import audit


class OverflowGeometryTests(unittest.TestCase):
    def test_extreme_finite_vertices_are_rejected(self):
        obj = "v 1e308 0 0\nv -1e308 0 0\nv 0 1e308 0\nv 0 0 1e308\nf 1 2 3 4\n"
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "overflow.obj"
            path.write_text(obj, encoding="utf-8")
            self.assertIn("nonfinite polygon geometry", [reason for _, reason in audit(path)])


if __name__ == "__main__":
    unittest.main()
