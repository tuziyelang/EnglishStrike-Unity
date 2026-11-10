import unittest
from audit_obj_geometry import audit


class CoordinateArityTests(unittest.TestCase):
    def test_invalid_extra_components(self):
        for record in ('v 0 1 2 3 4', 'vt 0 1 2 3', 'vn 0 1 2 3'):
            with self.subTest(record=record):
                self.assertFalse(audit(record)['valid'])

    def test_legal_components(self):
        for record in ('v 0 1 2', 'v 0 1 2 1', 'vt 0', 'vt 0 1', 'vt 0 1 2', 'vn 0 1 2'):
            with self.subTest(record=record):
                self.assertTrue(audit(record)['valid'])


if __name__ == '__main__':
    unittest.main()
