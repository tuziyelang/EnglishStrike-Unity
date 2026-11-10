"""Regression tests for strict OBJ ASCII floating-point tokens."""
import unittest
from audit_obj_geometry import audit


class ObjFloatTokenTests(unittest.TestCase):
    def test_reject_python_only_numeric_spellings(self):
        for tag, values in [('v', '1_0 0 0'), ('vt', '1_0 0'), ('vn', '0 0 1_0'),
                            ('v', '０ 0 0'), ('vt', '١ 0')]:
            with self.subTest(tag=tag, values=values):
                result = audit(f'{tag} {values}\\n')
                self.assertFalse(result['valid'])
                self.assertIn('invalid_' + tag + '_coordinates', [i['code'] for i in result['issues']])

    def test_accept_standard_decimal_and_exponent(self):
        for value in ['0', '-1.5', '+.25', '1.', '2e-3', '-3.1E+2']:
            with self.subTest(value=value):
                self.assertTrue(audit(f'v {value} 0 1\\n')['valid'])


if __name__ == '__main__':
    unittest.main()
