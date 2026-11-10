"""Regression coverage for invalid zero-length OBJ normals."""
import unittest
from audit_obj_geometry import audit


class ZeroNormalTests(unittest.TestCase):
    def test_zero_normal_rejected(self):
        self.assertIn('zero_length_normal',
                      [issue['code'] for issue in audit('vn 0 0 0')['issues']])

    def test_negative_zero_normal_rejected(self):
        self.assertIn('zero_length_normal',
                      [issue['code'] for issue in audit('vn -0.0 0 -0')['issues']])

    def test_nonzero_normal_allowed(self):
        self.assertTrue(audit('vn 0 1 0')['valid'])

    def test_nonfinite_normal_still_rejected(self):
        self.assertIn('invalid_vn_coordinates',
                      [issue['code'] for issue in audit('vn NaN 0 0')['issues']])


if __name__ == '__main__':
    unittest.main()
