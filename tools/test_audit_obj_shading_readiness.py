import tempfile
import unittest
from pathlib import Path
from audit_obj_shading_readiness import inspect_obj


class ShadingAuditTests(unittest.TestCase):
    def test_missing_uv_normals_and_undefined_material(self):
        with tempfile.TemporaryDirectory() as root:
            obj = Path(root) / 'a.obj'
            obj.write_text('mtllib a.mtl\nusemtl missing\nv 0 0 0\nf 1 1 1\n')
            result = inspect_obj(obj)
            self.assertEqual((result['faces_missing_uv'], result['faces_missing_normal']), (1, 1))
            self.assertEqual(result['undefined_materials'], ['missing'])
            self.assertEqual(result['missing_material_libraries'], ['a.mtl'])

    def test_complete_face_and_material(self):
        with tempfile.TemporaryDirectory() as root:
            obj = Path(root) / 'a.obj'
            (Path(root) / 'a.mtl').write_text('newmtl painted\n')
            obj.write_text('mtllib a.mtl\nusemtl painted\nv 0 0 0\nvt 0 0\nvn 0 1 0\nf 1/1/1 1/1/1 1/1/1\n')
            result = inspect_obj(obj)
            self.assertEqual(result['faces_missing_uv'], 0)
            self.assertEqual(result['faces_missing_normal'], 0)
            self.assertEqual(result['undefined_materials'], [])


if __name__ == '__main__':
    unittest.main()
