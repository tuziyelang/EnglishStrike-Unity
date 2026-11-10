"""OBJ face indices must use ASCII decimal digits, not Python-only spellings."""
import unittest
from audit_obj_geometry import audit


class ObjFaceIndexTokenTests(unittest.TestCase):
    def test_reject_unicode_and_underscores_in_all_index_positions(self):
        header = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        bad = ['١/1/1', '1/１/1', '1/1/١', '1_0/1/1', '1/+١/1']
        for corner in bad:
            with self.subTest(corner=corner):
                result = audit(header + 'f ' + corner + ' 2/1/1 3/1/1')
                self.assertFalse(result['valid'])
                self.assertTrue(any(i['code'].startswith('invalid_') for i in result['issues']))

    def test_accept_ascii_signed_indices(self):
        header = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        for face in ['f 1/1/1 2/1/1 3/1/1', 'f -3/-1/-1 -2/-1/-1 -1/-1/-1']:
            with self.subTest(face=face):
                self.assertTrue(audit(header + face)['valid'])


if __name__ == '__main__':
    unittest.main()
