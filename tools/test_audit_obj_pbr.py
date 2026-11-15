import unittest
import subprocess
import sys
import tempfile
from pathlib import Path
from audit_obj_pbr import inspect_obj

class ObjAuditTests(unittest.TestCase):
    def test_normal_cli_gate(self):
        script = Path(__file__).with_name('audit_obj_pbr.py')
        with tempfile.TemporaryDirectory() as tmp:
            obj = Path(tmp) / 'triangle.obj'
            obj.write_text('v 0 0 0\\nv 1 0 0\\nv 0 1 0\\nf 1 2 3\\n')
            result = subprocess.run([sys.executable, str(script), '--fail-on-missing-normals', str(obj)],
                                    capture_output=True, text=True)
            self.assertEqual(result.returncode, 1, result.stdout + result.stderr)
            result = subprocess.run([sys.executable, str(script), str(obj)],
                                    capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            obj.write_text('v 0 0 0\\nv 1 0 0\\nv 0 1 0\\nvn 0 0 1\\nf 1//1 2//1 3//1\\n')
            result = subprocess.run([sys.executable, str(script), '--fail-on-missing-normals', str(obj)],
                                    capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)

    def test_complete_triangle(self):
        source = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\nvn 0 0 1\nusemtl Steel\nf 1/1/1 2/2/1 3/3/1'
        r = inspect_obj(source)
        self.assertTrue(r['uv_ready'])
        self.assertEqual(r['material_faces'], {'Steel': 1})
    def test_missing_uv_and_normals(self):
        r = inspect_obj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3')
        self.assertEqual((r['faces_missing_uv'], r['faces_missing_normals']), (1, 1))
        self.assertFalse(r['uv_ready'])
    def test_out_of_range_and_duplicate(self):
        r = inspect_obj('v 0 0 0\nf 1 2 1')
        self.assertEqual(r['invalid_indices'], 1)
        self.assertEqual(r['degenerate_faces'], 1)
    def test_missing_position_index_is_invalid(self):
        source = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nf /1 2/1 3/1'
        r = inspect_obj(source)
        self.assertEqual(r['invalid_indices'], 1)
        self.assertFalse(r['uv_ready'])

    def test_extra_face_reference_fields_are_invalid(self):
        source = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1/9 2/1/1 3/1/1'
        r = inspect_obj(source)
        self.assertEqual(r['invalid_indices'], 1)
        self.assertFalse(r['uv_ready'])

    def test_inline_comments_do_not_become_face_vertices(self):
        source = ('v 0 0 0\n'
                  'v 1 0 0\n'
                  'v 0 1 0\n'
                  'vt 0 0\n'
                  'vn 0 0 1\n'
                  'f 1/1/1 2/1/1 3/1/1 # triangle comment')
        r = inspect_obj(source)
        self.assertEqual(r['invalid_indices'], 0)
        self.assertEqual(r['degenerate_faces'], 0)
        self.assertTrue(r['uv_ready'])

    def test_mixed_absolute_and_relative_duplicate_position(self):
        source = ('v 0 0 0\nv 1 0 0\nv 0 1 0\n'
                  'vt 0 0\nvt 1 0\nvt 0 1\n'
                  'f 1/1 2/2 -3/3')
        r = inspect_obj(source)
        self.assertEqual(r['invalid_indices'], 0)
        self.assertEqual(r['degenerate_faces'], 1)
        self.assertFalse(r['uv_ready'])

    def test_distinct_relative_positions_are_not_duplicates(self):
        source = ('v 0 0 0\nv 1 0 0\nv 0 1 0\n'
                  'vt 0 0\nvt 1 0\nvt 0 1\n'
                  'f -3/1 -2/2 -1/3')
        r = inspect_obj(source)
        self.assertEqual(r['degenerate_faces'], 0)
        self.assertTrue(r['uv_ready'])

    def test_negative_relative_indices(self):
        r = inspect_obj('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\nf -3/-3 -2/-2 -1/-1')
        self.assertEqual(r['invalid_indices'], 0)
        self.assertEqual(r['faces_missing_uv'], 0)

if __name__ == '__main__': unittest.main()
