"""Regression tests for default OBJ CLI acceptance of empty meshes."""
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


class EmptyMeshCliTests(unittest.TestCase):
    def run_audit(self, obj_text):
        script = Path(__file__).with_name('audit_obj_pbr.py')
        with tempfile.TemporaryDirectory() as tmp:
            obj = Path(tmp) / 'mesh.obj'
            obj.write_text(obj_text, encoding='utf-8')
            return subprocess.run([sys.executable, str(script), str(obj)],
                                  capture_output=True, text=True)

    def test_empty_obj_rejected_default(self):
        result = self.run_audit('v 0 0 0\n')
        self.assertEqual(result.returncode, 1, result.stdout + result.stderr)

    def test_valid_triangle_default_passes(self):
        result = self.run_audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n')
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


if __name__ == '__main__':
    unittest.main()
