import contextlib
import io
import tempfile
import unittest
from pathlib import Path
from check_obj_integrity import audit, main
from unittest.mock import patch


class CoverageTests(unittest.TestCase):
    def test_mixed_uv_and_normals(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'mesh.obj'
            p.write_text('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvn 0 0 1\nf 1/1/1 2/2/1 3//1\n')
            counts, uv, normals, corners, errors = audit(p, include_coverage=True)
            self.assertEqual((counts['f'], uv, normals, corners, errors), (1, 2, 3, 3, []))
            output = io.StringIO()
            with patch('sys.argv', ['audit', str(p)]), contextlib.redirect_stdout(output), self.assertRaises(SystemExit) as result:
                main()
            self.assertEqual(result.exception.code, 0)
            self.assertIn('1 face corners lack UVs', output.getvalue())

    def test_complete_uv_missing_normals(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / 'mesh.obj'
            p.write_text('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nf 1/1 2/1 3/1\n')
            _, uv, normals, corners, errors = audit(p, include_coverage=True)
            self.assertEqual((uv, normals, corners, errors), (3, 0, 3, []))


if __name__ == '__main__':
    unittest.main()
