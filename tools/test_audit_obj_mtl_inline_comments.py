import tempfile
import unittest
from pathlib import Path

from audit_obj_mtl_materials import audit


class MaterialInlineComments(unittest.TestCase):
    def test_inline_comments(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d)
            (root / 'mesh.obj').write_text('mtllib steel.mtl # asset note\nusemtl steel # asset note\n')
            (root / 'steel.mtl').write_text('newmtl steel # note\nmap_Kd steel.png # texture note\n')
            (root / 'steel.png').write_bytes(b'fixture')
            errors, notes = audit(root / 'mesh.obj')
            self.assertEqual(errors, [])
            self.assertNotIn('no texture maps referenced; MTL colors alone do not demonstrate PBR', notes)


if __name__ == '__main__':
    unittest.main()
