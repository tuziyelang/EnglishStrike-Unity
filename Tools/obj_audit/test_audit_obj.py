import tempfile
import unittest
from pathlib import Path
from audit_obj import audit

class ObjAuditTests(unittest.TestCase):
    def test_valid_and_invalid_indices(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'test.obj'
            path.write_text('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1\n')
            self.assertEqual(audit(path)[0], [])
            path.write_text(path.read_text().replace('3/1/1', '4/2/1'))
            self.assertTrue(any('out-of-range' in e for e in audit(path)[0]))

    def test_empty_corner_fields(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'test.obj'
            vertices = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
            for corner in ('1', '1/1', '1//1', '1/1/1'):
                path.write_text(vertices + f'f {corner} {corner} {corner}\n')
                self.assertEqual(audit(path)[0], [], corner)
            for corner in ('1/', '1//', '1/1/', '1///1'):
                path.write_text(vertices + f'f {corner} {corner} {corner}\n')
                self.assertTrue(any('malformed corner' in e for e in audit(path)[0]), corner)

    def test_invalid_geometry_coordinates(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'test.obj'
            for declaration, fragment in (
                ('v nan 0 0', 'non-finite v'),
                ('v inf 0 0', 'non-finite v'),
                ('vn 0 -inf 0', 'non-finite vn'),
                ('vt oops', 'invalid vt'),
                ('v 0 1', 'too few components'),
            ):
                path.write_text('v 0 0 0\\nv 1 0 0\\nv 0 1 0\\nf 1 2 3\\n' + declaration + '\\n')
                self.assertTrue(any(fragment in e for e in audit(path)[0]), declaration)

    def test_missing_material(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'test.obj'
            path.write_text('v 0 0 0\nf -1 -1 -1\nmtllib missing.mtl\nusemtl roof\n')
            errors, _ = audit(path)
            self.assertTrue(any('missing material' in e for e in errors))
            self.assertTrue(any('undefined material' in e for e in errors))

if __name__ == '__main__':
    unittest.main()
