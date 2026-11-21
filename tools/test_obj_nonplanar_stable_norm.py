"""Regression: a finite large polygon normal must not overflow when squared."""
import tempfile
import unittest
from pathlib import Path
from check_obj_nonplanar import audit


class StableNormalTests(unittest.TestCase):
    def test_large_planar_quad_is_valid(self):
        obj = "v 0 0 0\nv 1e100 0 0\nv 1e100 1e100 0\nv 0 1e100 0\nf 1 2 3 4\n"
        with tempfile.TemporaryDirectory() as tmp:
            path = Path(tmp) / "large_planar.obj"
            path.write_text(obj, encoding="utf-8")
            self.assertEqual([], audit(path))


if __name__ == "__main__":
    unittest.main()
