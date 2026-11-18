import unittest
from audit_obj_edges import audit

class TestObjEdgeAudit(unittest.TestCase):
    def test_closed_tetrahedron(self):
        obj = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\n' + '\n'.join('f '+s for s in ['1 2 3','1 4 2','2 4 3','1 3 4'])
        self.assertEqual(audit(obj)['boundary_edges'], 0)
        self.assertEqual(audit(obj)['nonmanifold_edges'], 0)
        self.assertEqual(audit(obj)['winding_conflict_edges'], 0)
    def test_open_triangle(self):
        self.assertEqual(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3')['boundary_edges'], 3)
    def test_three_faces_same_edge(self):
        obj = '\n'.join(['v 0 0 0']*5 + ['f 1 2 3','f 2 1 4','f 1 2 5'])
        self.assertEqual(audit(obj)['nonmanifold_edges'], 1)
    def test_negative_indices(self):
        self.assertEqual(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1')['triangles'], 1)
    def test_invalid_index(self):
        self.assertEqual(len(audit('v 0 0 0\nf 1 2 3')['invalid_faces']), 1)

    def test_same_direction_shared_edge(self):
        obj = '\\n'.join(['v 0 0 0']*4 + ['f 1 2 3', 'f 1 2 4'])
        self.assertEqual(audit(obj)['winding_conflict_edges'], 1)
    def test_opposite_direction_shared_edge(self):
        obj = '\\n'.join(['v 0 0 0']*4 + ['f 1 2 3', 'f 2 1 4'])
        self.assertEqual(audit(obj)['winding_conflict_edges'], 0)
    def test_quad_internal_diagonal(self):
        obj = '\\n'.join(['v 0 0 0']*4 + ['f 1 2 3 4'])
        self.assertEqual(audit(obj)['winding_conflict_edges'], 0)

if __name__ == '__main__':
    unittest.main()
