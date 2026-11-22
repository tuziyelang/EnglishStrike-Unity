#!/usr/bin/env python3
"""Read-only integrity gate for the six-part native Laser OBJ/PBR source ZIP."""
import hashlib
import io
import json
from pathlib import Path
import sys
import zipfile


def verify(root):
    root = Path(root)
    manifest = json.loads((root / "ES_Laser_UnityNative.manifest.json").read_text(encoding="utf-8"))
    count, size = manifest["part_count"], manifest["part_size"]
    if type(count) is not int or not 1 <= count <= 100 or type(size) is not int or size <= 0:
        raise ValueError("Invalid part count or size")
    chunks = []
    for i in range(1, count + 1):
        part = root / f"ES_Laser_UnityNative_SourcePack.zip.part{i:02d}"
        chunk = part.read_bytes()
        expected = size if i < count else manifest["total_bytes"] - size * (count - 1)
        if len(chunk) != expected:
            raise ValueError(f"Incorrect size: {part.name}")
        chunks.append(chunk)
    archive = b"".join(chunks)
    if len(archive) != manifest["total_bytes"] or hashlib.sha256(archive).hexdigest() != manifest["converted_bundle_sha256"]:
        raise ValueError("Bundle SHA256 or size mismatch")
    with zipfile.ZipFile(io.BytesIO(archive)) as z:
        names = z.namelist()
        if len(names) != len(set(names)) or set(names) != set(manifest["files"]):
            raise ValueError("ZIP members differ from manifest (or duplicate names)")
        # Bound total expansion and reject extreme compression ratios before extraction.
        total_expanded = 0
        for item in z.infolist():
            total_expanded += item.file_size
            if total_expanded > 128 * 1024 * 1024:
                raise ValueError("Total expanded ZIP size exceeds limit")
            if item.file_size > 1000 * max(item.compress_size, 1):
                raise ValueError("Suspicious ZIP compression ratio")
            if item.is_dir() or item.flag_bits & 1 or item.file_size > 100_000_000:
                raise ValueError("Unsupported directory, encrypted, or oversized member")
            name = item.filename
            if "/" in name or "\\" in name or name in (".", ".."):
                raise ValueError("Unsafe ZIP member path")
            with z.open(item) as handle:
                digest = hashlib.sha256()
                while True:
                    block = handle.read(65536)
                    if not block:
                        break
                    digest.update(block)
            if digest.hexdigest() != manifest["files"][name]:
                raise ValueError(f"Member SHA256 mismatch: {name}")
    return len(names)


if __name__ == "__main__":
    directory = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / "Assets/EnglishStrike/ArtSource/Combat/HighFidelityLaserNative"
    try:
        print(f"PASS: verified {verify(directory)} laser source files")
    except (OSError, ValueError, KeyError, zipfile.BadZipFile, RuntimeError) as exc:
        print(f"FAIL: {exc}", file=sys.stderr)
        sys.exit(1)
