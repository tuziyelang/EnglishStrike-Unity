"""Regression tests for geometrically zero-area OBJ faces."""
import unittest
from audit_obj_pbr import inspect_obj

class GeometryTests(unittest.TestCase):
    def test_collinear_distinct_indices(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 2 0 0\nf 1 2 3\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 1)
    def test_duplicate_coordinate_edge_with_distinct_indices(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 4\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 1)

    def test_duplicate_coordinate_closing_edge(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 0\nf 1 2 3 4\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 1)

    def test_nonadjacent_repeated_position(self):
        # Repeated non-neighbor corners create a self-touching polygon.
        obj = 'v 0 0 0\\nv 1 0 0\\nv 1 1 0\\nv 0 1 0\\nf 1 2 3 1 4\\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 1)

    def test_valid_triangle(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 0)
    def test_valid_quad(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\n'
        self.assertEqual(inspect_obj(obj)['degenerate_faces'], 0)

if __name__ == '__main__':
    unittest.main()
