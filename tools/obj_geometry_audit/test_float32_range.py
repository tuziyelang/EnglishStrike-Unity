"""Regression tests for finite Unity float32 coordinate limits."""
import unittest
from audit_obj_geometry import audit


class Float32RangeTests(unittest.TestCase):
    def test_out_of_range_vertex(self):
        report = audit("v 1e39 0 0\n")
        self.assertIn("invalid_v_coordinates", [x["code"] for x in report["issues"]])

    def test_out_of_range_texture_coordinate(self):
        report = audit("vt -1e39 0\n")
        self.assertIn("invalid_vt_coordinates", [x["code"] for x in report["issues"]])

    def test_out_of_range_normal(self):
        report = audit("vn 1e308 0 0\n")
        self.assertIn("invalid_vn_coordinates", [x["code"] for x in report["issues"]])

    def test_large_valid_vertex(self):
        report = audit("v 3.4e38 0 0\n")
        self.assertEqual([], report["issues"])

    def test_regular_vertex(self):
        report = audit("v 1 2 3\n")
        self.assertEqual([], report["issues"])


if __name__ == "__main__":
    unittest.main()
