"""Ensure OBJ face indices use ASCII integer spellings only."""
import unittest
from audit_obj_geometry import audit


class ObjIndexTokenTests(unittest.TestCase):
    def test_reject_nonstandard_integer_tokens(self):
        for bad in ('1_0', '١', '１２', '+', '--1', '1.0', '−1'):
            with self.subTest(bad=bad):
                report = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + bad + ' 2 3')
                self.assertIn('invalid_v_index', [issue['code'] for issue in report['issues']])

    def test_accept_ascii_signed_indices(self):
        for first in ('1', '+1', '-3', '0001'):
            with self.subTest(first=first):
                report = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + first + ' 2 3')
                self.assertTrue(report['valid'], report['issues'])


if __name__ == '__main__':
    unittest.main()
