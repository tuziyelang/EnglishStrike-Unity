import unittest
from audit_obj_geometry import audit


class GeometryAuditTests(unittest.TestCase):
    def test_positive_indices(self):
        self.assertTrue(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\nf 1/1/1 2/1/1 3/1/1')['valid'])

    def test_negative_indices(self):
        self.assertTrue(audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1')['valid'])

    def test_missing_uv(self):
        self.assertIn('out_of_range_vt', [x['code'] for x in audit('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1/1 2/1 3/1')['issues']])

    def test_zero_index(self):
        self.assertIn('out_of_range_v', [x['code'] for x in audit('v 0 0 0\nf 0 1 1')['issues']])

    def test_negative_normal(self):
        self.assertIn('out_of_range_vn', [x['code'] for x in audit('v 0 0 0\nf 1//-1 1//-1 1//-1')['issues']])

    def test_malformed_corner(self):
        self.assertIn('invalid_corner', [x['code'] for x in audit('v 0 0 0\nf /1 1 1')['issues']])

    def test_noninteger(self):
        self.assertIn('invalid_v_index', [x['code'] for x in audit('v 0 0 0\nf abc 1 1')['issues']])

    def test_short_face(self):
        self.assertIn('face_too_small', [x['code'] for x in audit('v 0 0 0\nf 1 1')['issues']])


if __name__ == '__main__':
    unittest.main()
