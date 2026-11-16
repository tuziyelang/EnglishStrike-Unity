import tempfile
import unittest
from pathlib import Path
from audit_obj_smoothing import inspect_obj


class AuditTests(unittest.TestCase):
    def check(self, data):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "test.obj"
            path.write_text(data)
            return inspect_obj(path)

    def test_valid(self):
        result = self.check("vn 0 0 1\ns 1\nf 1//1 2//1 3//1\n")
        self.assertEqual((result["missing_normal_corners"], result["invalid_normal_references"]), (0, 0))

    def test_missing(self):
        self.assertEqual(self.check("f 1 2 3\n")["missing_normal_corners"], 3)

    def test_invalid(self):
        self.assertEqual(self.check("vn 0 0 1\nf 1//2 2//0 3//-2\n")["invalid_normal_references"], 3)

    def test_mixed_smoothing(self):
        result = self.check("s 1\nf 1 2 3\ns off\nf 1 3 4\n")
        self.assertEqual((result["smooth_faces"], result["flat_faces"]), (1, 1))


if __name__ == "__main__":
    unittest.main()
