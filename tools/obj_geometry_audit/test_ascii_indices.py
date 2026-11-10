"""Regression coverage for OBJ face integer tokens."""
import unittest
from audit_obj_geometry import audit


class TestAsciiFaceIndices(unittest.TestCase):
    def test_valid_signed_indices(self):
        for face in ('f 1 2 3', 'f +1 +2 +3', 'f -3 -2 -1'):
            with self.subTest(face=face):
                self.assertTrue(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\n' + face)['valid'])

    def test_reject_python_only_integer_spellings(self):
        for bad in ('١', '1_0', '１２', '²'):
            with self.subTest(index=bad):
                result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + bad + ' 2 3')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_v_index', [issue['code'] for issue in result['issues']])


if __name__ == '__main__':
    unittest.main()
