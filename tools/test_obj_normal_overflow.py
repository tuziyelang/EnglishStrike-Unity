"""Regression for finite normal components whose squared magnitude overflows."""
import tempfile
import unittest
from pathlib import Path
from tools.verify_obj_mesh import inspect

class NormalOverflowTests(unittest.TestCase):
    def inspect_obj(self, normal):
        with tempfile.TemporaryDirectory() as directory:
            p = Path(directory) / 'mesh.obj'
            p.write_text('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\nvn '+normal+'\nf 1/1/1 2/2/1 3/3/1\n')
            return inspect(p, require_uv=True, require_normal=True)

    def test_overflowed_normal_magnitude(self):
        self.assertTrue(any('invalid normal' in x for x in self.inspect_obj('1e308 0 0')['errors']))

    def test_regular_normal(self):
        self.assertEqual([], self.inspect_obj('0 0 1')['errors'])

if __name__ == '__main__':
    unittest.main()
