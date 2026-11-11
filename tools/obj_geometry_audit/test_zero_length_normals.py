"""Reject zero-length OBJ normals while retaining valid signed normals."""
import unittest
from audit_obj_geometry import audit


class ZeroLengthNormalTests(unittest.TestCase):
    def test_zero_normal_rejected(self):
        for values in ('0 0 0', '-0.0 0 0', '0e3 0.0 -0'):
            with self.subTest(values=values):
                result = audit('vn ' + values)
                self.assertFalse(result['valid'])
                self.assertIn('zero_length_normal', [i['code'] for i in result['issues']])

    def test_nonzero_normal_accepted(self):
        for values in ('0 0 1', '-1 0 0', '0.00001 0 0'):
            with self.subTest(values=values):
                result = audit('vn ' + values)
                self.assertTrue(result['valid'])


if __name__ == '__main__':
    unittest.main()
