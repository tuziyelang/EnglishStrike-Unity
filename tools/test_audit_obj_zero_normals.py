"""Regression tests for zero-length OBJ normals (PBR shading gate)."""
import unittest
from audit_obj_pbr import inspect_obj

class ZeroLengthNormalTests(unittest.TestCase):
    def test_zero_normal_rejected(self):
        source = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 0\nf 1/1/1 2/1/1 3/1/1\n'
        report = inspect_obj(source)
        self.assertEqual(report['zero_length_normals'], 1)
        self.assertFalse(report['uv_ready'])

    def test_valid_normal_accepted(self):
        source = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n'
        report = inspect_obj(source)
        self.assertEqual(report['zero_length_normals'], 0)
        self.assertTrue(report['uv_ready'])

if __name__ == '__main__':
    unittest.main()
