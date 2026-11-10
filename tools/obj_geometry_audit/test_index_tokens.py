"""Regression coverage for strict ASCII OBJ face indices."""
import unittest
from audit_obj_geometry import audit


class ObjIndexTokenTests(unittest.TestCase):
    def test_reject_nonstandard_integer_tokens(self):
        for token in ('1_0', '١', '＋1', '1.0', '--1'):
            with self.subTest(token=token):
                result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + token + ' 2 3')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_v_index', [issue['code'] for issue in result['issues']])

    def test_accept_signed_ascii_indices(self):
        for face in ('1 2 3', '+1 +2 +3', '-3 -2 -1'):
            with self.subTest(face=face):
                result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + face)
                self.assertTrue(result['valid'], result['issues'])


if __name__ == '__main__':
    unittest.main()
