"""Regression tests for strict OBJ ASCII floating-point tokens."""
import unittest
from audit_obj_geometry import audit


class ObjFloatTokenTests(unittest.TestCase):
    def test_reject_python_only_numeric_spellings(self):
        for tag, values in [('v', '1_0 0 0'), ('vt', '1_0 0'), ('vn', '0 0 1_0'),
                            ('v', '０ 0 0'), ('vt', '١ 0')]:
            with self.subTest(tag=tag, values=values):
                result = audit(f'{tag} {values}')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_' + tag + '_coordinates', [i['code'] for i in result['issues']])

    def test_accept_standard_decimal_and_exponent(self):
        for value in ['0', '-1.5', '+.25', '1.', '2e-3', '-3.1E+2']:
            with self.subTest(value=value):
                self.assertTrue(audit(f'v {value} 0 1')['valid'])


if __name__ == '__main__':
    unittest.main()


class ObjIndexTokenTests(unittest.TestCase):
    def test_reject_python_only_index_spellings(self):
        prefix = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        for corner, expected in [('1_0', 'invalid_v_index'), ('١', 'invalid_v_index'),
                                 ('1/1_0', 'invalid_vt_index'), ('1//١', 'invalid_vn_index')]:
            with self.subTest(corner=corner):
                result = audit(prefix + f'f {corner} 2 3')
                self.assertIn(expected, [issue['code'] for issue in result['issues']])

    def test_allow_ascii_signed_indices(self):
        prefix = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        self.assertTrue(audit(prefix + 'f +1/+1/+1 -2/-1/-1 3/1/1')['valid'])
