import unittest
from check_obj_uv_area import audit

class UVAreaTests(unittest.TestCase):
    def test_valid(self):
        self.assertEqual(audit('vt 0 0\nvt 1 0\nvt 0 1\nf 1/1 2/2 3/3'), [])
    def test_collapsed(self):
        self.assertEqual(audit('vt 0 0\nvt 1 0\nvt 2 0\nf 1/1 2/2 3/3'), [(4, 'collapsed UV triangle')])
    def test_negative_indices(self):
        self.assertEqual(audit('vt 0 0\nvt 1 0\nvt 0 1\nf 1/-3 2/-2 3/-1'), [])
    def test_missing_uv_skipped(self):
        self.assertEqual(audit('f 1 2 3'), [])
    def test_invalid_index(self):
        self.assertEqual(audit('vt 0 0\nf 1/1 2/2 3/1'), [(2, 'invalid UV index')])

if __name__ == '__main__':
    unittest.main()
