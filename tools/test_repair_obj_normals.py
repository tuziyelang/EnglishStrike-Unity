import unittest
from repair_obj_normals import repair

class RepairTests(unittest.TestCase):
    def test_triangle_with_uv(self):
        result, count = repair('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nf 1/1 2/1 3/1\n')
        self.assertEqual(count, 1)
        self.assertIn('vn 0 0 1\n', result)
        self.assertIn('f 1/1/1 2/1/1 3/1/1\n', result)
    def test_negative_indices(self):
        result, count = repair('v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n')
        self.assertEqual(count, 1)
        self.assertIn('f -3//1 -2//1 -1//1', result)
    def test_degenerate_rejected(self):
        with self.assertRaisesRegex(ValueError, 'degenerate'):
            repair('v 0 0 0\nv 1 0 0\nf 1 2 1\n')
    def test_preserve_material(self):
        result, _ = repair('mtllib a.mtl\nusemtl Steel\nv 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n')
        self.assertIn('usemtl Steel', result)

if __name__ == '__main__': unittest.main()
