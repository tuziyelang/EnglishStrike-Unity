"""Regression tests for OBJ texture coordinate and normal component counts."""
import unittest

from audit_obj_geometry import audit


class ComponentCountTests(unittest.TestCase):
    def test_valid_uv_component_counts(self):
        for row in ("vt 0.5", "vt 0.5 0.2", "vt 0.5 0.2 0.0"):
            with self.subTest(row=row):
                self.assertTrue(audit(row)["valid"])

    def test_uv_four_components_rejected(self):
        report = audit("vt 0.5 0.2 0.0 1.0")
        self.assertIn("invalid_vt_coordinates", [i["code"] for i in report["issues"]])

    def test_normal_requires_exactly_three_components(self):
        self.assertTrue(audit("vn 0 1 0")["valid"])
        for row in ("vn 0 1", "vn 0 1 0 1"):
            with self.subTest(row=row):
                report = audit(row)
                self.assertIn("invalid_vn_coordinates", [i["code"] for i in report["issues"]])


if __name__ == "__main__":
    unittest.main()
