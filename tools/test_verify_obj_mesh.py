import tempfile
import unittest
from pathlib import Path
from verify_obj_mesh import inspect

class ObjGateTests(unittest.TestCase):
    def check(self, data, expected_ok, **kwargs):
        with tempfile.TemporaryDirectory() as d:
            path = Path(d) / 'mesh.obj'
            path.write_text(data)
            result = inspect(path, **kwargs)
            self.assertEqual(not result['errors'], expected_ok, result)
            return result

    def test_valid_negative_indices_and_quad(self):
        data = 'v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 1 1\nvt 0 1\nvn 0 0 1\nf -4/1/1 -3/2/1 -2/3/1 -1/4/1\n'
        self.assertEqual(self.check(data, True, require_uv=True, require_normal=True)['triangles'], 2)

    def test_missing_uv(self):
        self.check('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3', False, require_uv=True)

    def test_bad_index(self):
        self.check('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 4', False)

    def test_degenerate(self):
        self.check('v 0 0 0\nv 1 0 0\nv 2 0 0\nf 1 2 3', False)

    def test_nonfinite(self):
        self.check('v nan 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3', False)

if __name__ == '__main__':
    unittest.main()
