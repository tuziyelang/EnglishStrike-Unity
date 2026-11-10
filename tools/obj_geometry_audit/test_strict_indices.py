import unittest
from audit_obj_geometry import audit


class StrictIndexTests(unittest.TestCase):
    def test_reject_python_integer_underscore(self):
        obj = ''.join('v 0 0 0\n' for _ in range(10)) + 'f 1_0 2 3\n'
        self.assertIn('invalid_v_index', [x['code'] for x in audit(obj)['issues']])

    def test_reject_unicode_digits(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nf ١ 2 3\n'
        self.assertIn('invalid_v_index', [x['code'] for x in audit(obj)['issues']])

    def test_valid_signed_indices(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nf +1 -2 3\n'
        self.assertTrue(audit(obj)['valid'])


if __name__ == '__main__':
    unittest.main()
