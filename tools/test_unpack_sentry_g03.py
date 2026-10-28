"""Dependency-free tests for the opt-in Sentry candidate unpacker."""
import gzip
import hashlib
import unittest

from unpack_sentry_g03 import verify_payload


class UnpackTests(unittest.TestCase):
    def setUp(self):
        self.obj = b"# Blender test\nmtllib ES_Sentry_G03_export.mtl\nv 0 0 0\n"
        self.archive = gzip.compress(self.obj, mtime=0)
        self.archive_sha = hashlib.sha256(self.archive).hexdigest()
        self.obj_sha = hashlib.sha256(self.obj).hexdigest()

    def test_valid_payload(self):
        self.assertEqual(verify_payload(self.archive, self.archive_sha, self.obj_sha), self.obj)

    def test_corrupted_archive_rejected(self):
        with self.assertRaises(ValueError):
            verify_payload(self.archive + b"x", self.archive_sha, self.obj_sha)

    def test_wrong_obj_digest_rejected(self):
        with self.assertRaises(ValueError):
            verify_payload(self.archive, self.archive_sha, "0" * 64)

    def test_wrong_mtl_reference_rejected(self):
        obj = b"# Blender test\nmtllib other.mtl\n"
        compressed = gzip.compress(obj, mtime=0)
        with self.assertRaises(ValueError):
            verify_payload(compressed, hashlib.sha256(compressed).hexdigest(), hashlib.sha256(obj).hexdigest())


if __name__ == "__main__":
    unittest.main()
