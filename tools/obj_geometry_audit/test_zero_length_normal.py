import unittest
from audit_obj_geometry import audit


class ZeroLengthNormalTests(unittest.TestCase):
    def test_zero_normal_rejected(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nvn 0 0 0\nf 1//1 2//1 3//1\n"
        self.assertIn("invalid_vn_coordinates", [i["code"] for i in audit(obj)["issues"]])

    def test_negative_zero_normal_rejected(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nvn -0.0 0 0\nf 1//1 2//1 3//1\n"
        self.assertFalse(audit(obj)["valid"])

    def test_nonzero_normal_accepted(self):
        obj = "v 0 0 0\nv 1 0 0\nv 0 1 0\nvn 0 0 1\nf 1//1 2//1 3//1\n"
        self.assertTrue(audit(obj)["valid"])


if __name__ == "__main__":
    unittest.main()
