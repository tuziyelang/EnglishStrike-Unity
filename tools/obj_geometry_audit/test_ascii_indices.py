"""Regression tests for ASCII-only OBJ face index parsing."""
import unittest

from audit_obj_geometry import audit


class FaceIndexTokenTests(unittest.TestCase):
    def test_reject_non_ascii_and_noncanonical_indices(self):
        for token in ('١', '１２', '1_0', '0x1', '--1'):
            with self.subTest(token=token):
                result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + token + ' 2 3\n')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_v_index', [issue['code'] for issue in result['issues']])

    def test_allow_ascii_signed_indices(self):
        for corners in ('1 2 3', '+1 +2 +3', '-3 -2 -1'):
            with self.subTest(corners=corners):
                result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + corners + '\n')
                self.assertTrue(result['valid'], result['issues'])


if __name__ == '__main__':
    unittest.main()
