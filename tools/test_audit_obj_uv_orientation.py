import unittest
from audit_obj_uv_orientation import audit


class TestObjUvOrientation(unittest.TestCase):
    def test_mirrored_and_regular(self):
        data = 'vt 0 0\nvt 1 0\nvt 0 1\nf 1/1 2/2 3/3\nf 1/1 3/3 2/2\n'
        result = audit(data)
        self.assertEqual((result['positive'], result['negative']), (1, 1))
        self.assertTrue(result['mixed_orientation'])

    def test_negative_relative_index(self):
        self.assertEqual(audit('vt 0 0\nvt 1 0\nvt 0 1\nf 1/-3 2/-2 3/-1')['positive'], 1)

    def test_missing_and_degenerate(self):
        result = audit('vt 0 0\nvt 1 0\nvt 2 0\nf 1/1 2/2 3/3\nf 1 2 3')
        self.assertEqual((result['degenerate'], result['missing_uv']), (1, 1))


if __name__ == '__main__':
    unittest.main()
