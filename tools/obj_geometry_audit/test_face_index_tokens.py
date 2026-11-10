"""Regression tests for strict OBJ face-index spelling."""
import unittest
from audit_obj_geometry import audit


class FaceIndexTokensTest(unittest.TestCase):
    def test_reject_python_only_and_unicode_indices(self):
        for token in ('1_0', '١', '１', '+١', '0x1'):
            with self.subTest(token=token):
                report = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + token + ' 2 3\n')
                self.assertFalse(report['valid'])
                self.assertIn('invalid_v_index', [issue['code'] for issue in report['issues']])

    def test_accept_ascii_signed_decimal_indices(self):
        for face in ('1 2 3', '+1 +2 +3', '-3 -2 -1'):
            with self.subTest(face=face):
                report = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf ' + face + '\n')
                self.assertTrue(report['valid'], report['issues'])

    def test_reject_non_ascii_texture_and_normal_indices(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/١/1 2/1/1 3/1/1\n'
        report = audit(obj)
        self.assertIn('invalid_vt_index', [issue['code'] for issue in report['issues']])
        obj = obj.replace('1/١/1', '1/1/１')
        report = audit(obj)
        self.assertIn('invalid_vn_index', [issue['code'] for issue in report['issues']])


if __name__ == '__main__':
    unittest.main()
