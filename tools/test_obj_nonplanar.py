import tempfile
import unittest
from pathlib import Path
from check_obj_nonplanar import audit


class AuditTests(unittest.TestCase):
    def check(self, data):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "model.obj"
            path.write_text(data)
            return audit(path)

    def test_planar_quad(self):
        self.assertEqual([], self.check("v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\n"))

    def test_nonplanar_quad(self):
        self.assertEqual([(5, "nonplanar polygon")], self.check("v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0.1\nf 1 2 3 4\n"))

    def test_negative_indices(self):
        self.assertEqual([(5, "nonplanar polygon")], self.check("v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0.1\nf -4 -3 -2 -1\n"))

    def test_triangle(self):
        self.assertEqual([], self.check("v 0 0 0\nv 1 0 0\nv 0 1 1\nf 1 2 3\n"))

    def test_bad_index(self):
        self.assertEqual([(5, "invalid vertex index")], self.check("v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 5\n"))


if __name__ == "__main__":
    unittest.main()
