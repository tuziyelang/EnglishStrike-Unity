import tempfile
import unittest
from pathlib import Path
from check_meta_guids import audit

class MetaGuidTests(unittest.TestCase):
    def test_valid_case_insensitive_unique(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / 'a.meta').write_text('guid: ' + 'A' * 32 + '\n')
            (root / 'b.meta').write_text('guid: ' + 'b' * 32 + '\n')
            self.assertEqual(audit(root), [])

    def test_duplicate_and_malformed(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / 'a.meta').write_text('guid: ' + 'a' * 32 + '\n')
            (root / 'b.meta').write_text('guid: ' + 'A' * 32 + '\n')
            (root / 'c.meta').write_text('guid: not-a-guid\n')
            errors = audit(root)
            self.assertEqual(len(errors), 2)
            self.assertTrue(any('duplicate' in e for e in errors))

if __name__ == '__main__':
    unittest.main()
