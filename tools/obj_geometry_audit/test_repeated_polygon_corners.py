import unittest
from audit_obj_geometry import audit


class RepeatedPolygonCornerTests(unittest.TestCase):
    def test_quad_repeated_first_corner(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 1\n"
        self.assertIn("degenerate_face_repeated_vertices", [i["code"] for i in audit(obj)["issues"]])

    def test_mixed_relative_and_absolute_same_corner(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1 1\n"
        self.assertIn("degenerate_face_repeated_vertices", [i["code"] for i in audit(obj)["issues"]])

    def test_four_distinct_corners_remain_valid(self):
        obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\n"
        self.assertTrue(audit(obj)["valid"])


if __name__ == "__main__":
    unittest.main()
