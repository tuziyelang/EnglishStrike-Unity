"""Reject malformed or non-finite OBJ coordinate records."""
import unittest
from audit_obj_pbr import inspect_obj

class CoordinateTests(unittest.TestCase):
    def test_nan_vertex(self):
        r = inspect_obj('v nan 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n')
        self.assertEqual(r['invalid_coordinates'], 1)
    def test_infinite_uv(self):
        r = inspect_obj('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt inf 0\nf 1/1 2/1 3/1\n')
        self.assertEqual(r['invalid_coordinates'], 1)
        self.assertFalse(r['uv_ready'])
    def test_valid_triangle(self):
        r = inspect_obj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n')
        self.assertEqual(r['invalid_coordinates'], 0)

if __name__ == '__main__':
    unittest.main()
