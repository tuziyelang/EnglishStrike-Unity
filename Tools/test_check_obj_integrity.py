"""Run with python -m unittest discover -s Tools -p 'test_*.py'."""
import tempfile
import unittest
from pathlib import Path
from check_obj_integrity import audit


class ObjIntegrityTests(unittest.TestCase):
    def check(self, source):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "test.obj"
            path.write_text(source)
            return audit(path)

    def test_valid_negative_indices(self):
        counts, uv, normals, errors = self.check(
            "v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n")
        self.assertEqual(counts["f"], 1)
        self.assertEqual(errors, [])

    def test_out_of_range(self):
        *_, errors = self.check("v 0 0 0\nf 1 2 3\n")
        self.assertTrue(any("invalid v index" in e for e in errors))

    def test_invalid_indices_not_counted_as_coverage(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "test.obj"
            path.write_text("v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/2/1 3/1/0\n")
            counts, uv, normals, corners, errors = audit(path, include_coverage=True)
            self.assertEqual((uv, normals, corners), (2, 2, 3))
            self.assertTrue(any("invalid vt index" in e for e in errors))
            self.assertTrue(any("invalid vn index" in e for e in errors))

    def test_uv_normal(self):
        counts, uv, normals, errors = self.check(
            "v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n")
        self.assertEqual((uv, normals), (3, 3))
        self.assertFalse(errors)


if __name__ == "__main__":
    unittest.main()
