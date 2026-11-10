import unittest
from audit_obj_geometry import audit


class ZeroAreaTriangleTests(unittest.TestCase):
    def test_collinear_distinct_indices(self):
        obj = "v 0 0 0\nv 1 1 1\nv 2 2 2\nf 1 2 3\n"
        self.assertIn("degenerate_face_zero_area", [x["code"] for x in audit(obj)["issues"]])

    def test_non_collinear(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertTrue(audit(obj)["valid"])

    def test_tiny_valid_triangle(self):
        obj = "v 0 0 0\nv 1e-100 0 0\nv 0 1e-100 0\nf 1 2 3\n"
        self.assertTrue(audit(obj)["valid"])

    def test_same_position_different_indices(self):
        obj = "v 0 0 0\nv 0 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertIn("degenerate_face_zero_area", [x["code"] for x in audit(obj)["issues"]])


if __name__ == "__main__":
    unittest.main()
