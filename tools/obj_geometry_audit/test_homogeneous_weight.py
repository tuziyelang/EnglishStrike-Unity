import unittest
from audit_obj_geometry import audit


class HomogeneousVertexWeightTests(unittest.TestCase):
    def test_zero_weight_rejected(self):
        obj = "v 0 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertIn("invalid_v_coordinates", [issue["code"] for issue in audit(obj)["issues"]])

    def test_negative_zero_weight_rejected(self):
        obj = "v 0 0 0 -0.0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertFalse(audit(obj)["valid"])

    def test_valid_homogeneous_weight(self):
        obj = "v 0 0 0 1\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertTrue(audit(obj)["valid"])

    def test_implicit_weight(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n"
        self.assertTrue(audit(obj)["valid"])


if __name__ == "__main__":
    unittest.main()
