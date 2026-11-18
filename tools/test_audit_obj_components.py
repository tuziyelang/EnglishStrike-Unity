import unittest
from audit_obj_components import audit

class TestComponents(unittest.TestCase):
    def test_islands_and_unused(self):
        data = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nv 5 0 0\nv 6 0 0\nv 5 1 0\nv 9 9 9\nf 1 2 3\nf -4 -3 -2\n'
        self.assertEqual(audit(data)['island_vertex_counts'], [3, 3])
        self.assertEqual(audit(data)['unused_vertices'], 1)
    def test_shared_vertex_connects(self):
        self.assertEqual(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\nf 1 2 3\nf 1 3 4')['islands'], 1)
    def test_bad_index(self):
        with self.assertRaisesRegex(ValueError, 'out of range'):
            audit('v 0 0 0\nf 1 2 3')
    def test_no_faces(self):
        self.assertEqual(audit('v 0 0 0')['islands'], 0)

if __name__ == '__main__':
    unittest.main()
