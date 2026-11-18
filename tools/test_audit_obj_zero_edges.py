import unittest
from audit_obj_components import audit

class ZeroEdgeTests(unittest.TestCase):
    def test_duplicate_position_different_index(self):
        mesh = 'v 0 0 0\nv 0 0 0\nv 1 0 0\nf 1 2 3\n'
        self.assertEqual(audit(mesh)['zero_length_face_edges'], 1)
        self.assertEqual(audit(mesh)['degenerate_faces'], 0)

    def test_negative_indices(self):
        mesh = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1\n'
        self.assertEqual(audit(mesh)['zero_length_face_edges'], 0)

    def test_repeated_corner(self):
        mesh = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 1\n'
        self.assertEqual(audit(mesh)['zero_length_face_edges'], 1)

    def test_nonfinite(self):
        with self.assertRaisesRegex(ValueError, 'non-finite'):
            audit('v nan 0 0\n')

    def test_missing_coordinate(self):
        with self.assertRaisesRegex(ValueError, 'three coordinates'):
            audit('v 1 2\n')

if __name__ == '__main__':
    unittest.main()
