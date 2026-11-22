"""Run: python -m unittest discover -s tools -p 'test_verify_laser_native_zip.py'"""
import hashlib
import io
import json
from pathlib import Path
import tempfile
import unittest
import zipfile
from verify_laser_native_zip import verify


class LaserSourceVerificationTests(unittest.TestCase):
    def make_pack(self, root, tamper=False):
        members = {"model.obj": b"v 0 0 0\n"}
        buffer = io.BytesIO()
        with zipfile.ZipFile(buffer, "w") as z:
            for name, data in members.items():
                z.writestr(name, data)
        payload = buffer.getvalue()
        (root / "ES_Laser_UnityNative_SourcePack.zip.part01").write_bytes(payload)
        manifest = {
            "part_count": 1, "part_size": 180000, "total_bytes": len(payload),
            "converted_bundle_sha256": hashlib.sha256(payload).hexdigest(),
            "files": {k: hashlib.sha256(v).hexdigest() for k, v in members.items()}
        }
        if tamper:
            manifest["files"]["model.obj"] = "0" * 64
        (root / "ES_Laser_UnityNative.manifest.json").write_text(json.dumps(manifest))

    def test_valid(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            self.make_pack(root)
            self.assertEqual(verify(root), 1)

    def test_bad_member_hash(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            self.make_pack(root, tamper=True)
            with self.assertRaisesRegex(ValueError, "Member SHA256"):
                verify(root)

    def test_bad_part_size(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            self.make_pack(root)
            (root / "ES_Laser_UnityNative_SourcePack.zip.part01").write_bytes(b"bad")
            with self.assertRaises(ValueError):
                verify(root)


    def test_reject_high_compression_ratio(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            buffer = io.BytesIO()
            with zipfile.ZipFile(buffer, "w", compression=zipfile.ZIP_DEFLATED) as z:
                z.writestr("model.obj", b"0" * 2_000_000)
            payload = buffer.getvalue()
            (root / "ES_Laser_UnityNative_SourcePack.zip.part01").write_bytes(payload)
            manifest = {
                "part_count": 1, "part_size": 180000, "total_bytes": len(payload),
                "converted_bundle_sha256": hashlib.sha256(payload).hexdigest(),
                "files": {"model.obj": hashlib.sha256(b"0" * 2_000_000).hexdigest()}
            }
            (root / "ES_Laser_UnityNative.manifest.json").write_text(json.dumps(manifest))
            with self.assertRaisesRegex(ValueError, "compression ratio"):
                verify(root)

if __name__ == "__main__":
    unittest.main()
