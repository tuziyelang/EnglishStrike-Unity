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


    def test_reject_dangling_slashes(self):
        prefix = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        for bad in ('1/', '1//', '1/1/', '1///1'):
            with self.subTest(bad=bad):
                result = audit(prefix + f'f {bad} 2 3')
                self.assertIn('invalid_corner', [x['code'] for x in result['issues']])

    def test_allow_optional_uv_and_normal(self):
        prefix = 'v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvn 0 0 1\n'
        for good in ('1', '1/1', '1//1', '1/1/1'):
            with self.subTest(good=good):
                self.assertTrue(audit(prefix + f'f {good} 2 3')['valid'])



    def test_reject_nonfinite_coordinates(self):
        for tag, values in (('v', 'nan 0 0'), ('v', '0 inf 0'),
                            ('vn', '0 0 -inf'), ('vt', 'nan 0'),
                            ('v', 'abc 0 0')):
            with self.subTest(tag=tag, values=values):
                report = audit(f'{tag} {values}')
                self.assertIn('invalid_' + tag + '_coordinates',
                              [issue['code'] for issue in report['issues']])

    def test_reject_short_coordinate_records(self):
        for line in ('v 1 2', 'vn 0 1', 'vt'):
            with self.subTest(line=line):
                self.assertFalse(audit(line)['valid'])

    def test_accept_finite_optional_components(self):
        report = audit('v 0 1 2 1\nvt 0.2 0.3 0.4\nvn 0 0 1')
        self.assertTrue(report['valid'])
        self.assertEqual(report['counts'], {'v': 1, 'vt': 1, 'vn': 1, 'f': 0})


    def test_reject_extra_uv_normal_components(self):
        for record, expected in (('vt 0 0 0 1', 'invalid_vt_coordinates'),
                                 ('vn 0 0 1 2', 'invalid_vn_coordinates')):
            with self.subTest(record=record):
                self.assertIn(expected, [issue['code'] for issue in audit(record)['issues']])

    def test_allow_spec_valid_uv_normal_arity(self):
        for record in ('vt 0', 'vt 0 1', 'vt 0 1 2', 'vn 0 0 1'):
            with self.subTest(record=record):
                self.assertTrue(audit(record)['valid'])

    def test_reject_extra_vertex_components(self):
        for record in ('v 0 0 0 1 2', 'v 0 0 0 1 2 3'):
            with self.subTest(record=record):
                self.assertIn('invalid_v_coordinates',
                              [issue['code'] for issue in audit(record)['issues']])

    def test_accept_homogeneous_vertex_coordinate(self):
        self.assertTrue(audit('v 0 1 2 1')['valid'])

    def test_reject_zero_homogeneous_w(self):
        self.assertIn('invalid_v_coordinates',
                      [issue['code'] for issue in audit('v 1 2 3 0')['issues']])

    def test_allow_nonzero_homogeneous_w(self):
        for record in ('v 1 2 3 -1', 'v 1 2 3 0.5', 'v 1 2 3'):
            with self.subTest(record=record):
                self.assertTrue(audit(record)['valid'])


if __name__ == '__main__':
    unittest.main()
