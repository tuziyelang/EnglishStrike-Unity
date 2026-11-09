import tempfile
import unittest
from pathlib import Path
from audit_obj_mtl_materials import audit

class ObjMtlAuditTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.obj = self.root / 'model.obj'
        self.mtl = self.root / 'model.mtl'
        self.obj.write_text('mtllib model.mtl\nusemtl paint\nv 0 0 0\n')
        self.mtl.write_text('newmtl paint\nKd 1 0 0\n')

    def test_valid_legacy_material_reports_no_textures(self):
        errors, notes = audit(self.obj)
        self.assertEqual(errors, [])
        self.assertTrue(notes)

    def test_missing_material(self):
        self.obj.write_text('mtllib model.mtl\nusemtl unknown\n')
        self.assertIn('undefined material: unknown', audit(self.obj)[0])

    def test_missing_texture(self):
        self.mtl.write_text('newmtl paint\nmap_Kd missing.png\n')
        self.assertIn('missing or unsafe texture: missing.png', audit(self.obj)[0])

    def test_texture_path_traversal(self):
        self.mtl.write_text('newmtl paint\nmap_Kd ../outside.png\n')
        self.assertIn('missing or unsafe texture: ../outside.png', audit(self.obj)[0])

    def test_duplicate_material(self):
        self.mtl.write_text('newmtl paint\nnewmtl paint\n')
        self.assertIn('duplicate material: paint', audit(self.obj)[0])

    def test_valid_texture(self):
        (self.root / 'paint.png').write_bytes(b'fake')
        self.mtl.write_text('newmtl paint\nmap_Kd paint.png\n')
        self.assertEqual(audit(self.obj), ([], []))

    def test_inline_comments_in_obj_and_mtl(self):
        self.obj.write_text('mtllib model.mtl # source file\\nusemtl paint # selected material\\n')
        self.mtl.write_text('newmtl paint # definition\\nmap_Kd paint.png # texture\\n')
        (self.root / 'paint.png').write_bytes(b'fake')
        self.assertEqual(audit(self.obj), ([], []))

    def test_missing_mtl(self):
        self.mtl.unlink()
        self.assertTrue(audit(self.obj)[0])

    def test_map_options_fail_closed(self):
        self.mtl.write_text('newmtl paint\nmap_Kd -s 1 1 1 paint.png\n')
        self.assertTrue(audit(self.obj)[0])

if __name__ == '__main__':
    unittest.main()
