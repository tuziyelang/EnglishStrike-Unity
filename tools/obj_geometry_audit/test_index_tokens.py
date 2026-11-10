"""Regression checks for strict ASCII OBJ face index tokens."""
import unittest
from audit_obj_geometry import audit


class ObjIndexTokenTests(unittest.TestCase):
    def test_reject_python_only_or_unicode_indices(self):
        for token in ('1_0', '١', '１２', '--1', '1.0'):
            with self.subTest(token=token):
                result = audit(f'v 0 0 0\nv 1 0 0\nv 0 1 0\nf {token} 2 3')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_v_index', [item['code'] for item in result['issues']])

    def test_accept_standard_signed_decimal_indices(self):
        for token in ('1', '+1', '-3', '0001'):
            with self.subTest(token=token):
                result = audit(f'v 0 0 0\nv 1 0 0\nv 0 1 0\nf {token} 2 3')
                self.assertTrue(result['valid'])


if __name__ == '__main__':
    unittest.main()
