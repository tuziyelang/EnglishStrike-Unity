import unittest
from audit_obj_geometry import audit


class EmptyMeshTests(unittest.TestCase):
    def test_empty_file_rejected(self):
        result = audit('')
        self.assertFalse(result['valid'])
        self.assertIn('no_faces', [item['code'] for item in result['issues']])

    def test_vertices_without_faces_rejected(self):
        result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\n')
        self.assertFalse(result['valid'])

    def test_triangle_accepted(self):
        result = audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3\n')
        self.assertTrue(result['valid'])


if __name__ == '__main__':
    unittest.main()
