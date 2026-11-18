import unittest
from audit_obj_components import audit

V = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\n'

class DegenerateFaceTests(unittest.TestCase):
    def test_valid_triangle(self):
        self.assertEqual(audit(V + 'f 1 2 3\n')['degenerate_faces'], 0)
    def test_duplicate_corner(self):
        result = audit(V + 'f 1 2 2\n')
        self.assertEqual(result['degenerate_faces'], 1)
        self.assertEqual(result['islands'], 1)
    def test_nonadjacent_duplicate_quad(self):
        self.assertEqual(audit(V + 'f 1 2 3 1\n')['degenerate_faces'], 1)
    def test_negative_relative_indices(self):
        self.assertEqual(audit(V + 'f -4 -3 -4\n')['degenerate_faces'], 1)
    def test_multiple_faces(self):
        result = audit(V + 'f 1 2 3\nf 1 1 4\n')
        self.assertEqual(result['faces'], 2)
        self.assertEqual(result['degenerate_faces'], 1)

if __name__ == '__main__':
    unittest.main()
