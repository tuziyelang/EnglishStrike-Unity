#!/usr/bin/env python3
"""Verify staged split gzip OBJ packs before attempting Unity import."""
import argparse
import gzip
import io
import hashlib
import json
import re
from pathlib import Path


def verify(manifest_path: Path) -> dict:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    name = manifest["name"]
    if not isinstance(name, str) or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9_.-]*", name) or name in (".", ".."):
        raise ValueError("Unsafe asset name")
    count = manifest["part_count"]
    if type(count) is not int or not 1 <= count <= 999:
        raise ValueError("Invalid part_count")
    if manifest["format"] != "gzip-concatenated-binary-parts":
        raise ValueError("Unsupported archive format")
    part_size = manifest["part_size"]
    if type(part_size) is not int or part_size <= 0:
        raise ValueError("Invalid part_size")
    for field in ("compressed_bytes", "uncompressed_bytes"):
        value = manifest[field]
        if type(value) is not int or value <= 0:
            raise ValueError(f"Invalid {field}")
    for field in ("compressed_sha256", "uncompressed_sha256"):
        digest = manifest[field]
        if not isinstance(digest, str) or re.fullmatch(r"[0-9a-fA-F]{64}", digest) is None:
            raise ValueError(f"Invalid {field}")
    # Check disk sizes before allocating memory for any part payload.
    paths = [manifest_path.parent / f"{name}.obj.gz.part{i:02d}" for i in range(1, count + 1)]
    sizes = [path.stat().st_size for path in paths]
    for i, (path, size) in enumerate(zip(paths, sizes)):
        if (i < count - 1 and size != part_size) or (i == count - 1 and not 1 <= size <= part_size):
            raise ValueError(f"Unexpected part size: {path.name}")
    if sum(sizes) != manifest["compressed_bytes"]:
        raise ValueError("Compressed byte count mismatch")
    chunks = [path.read_bytes() for path in paths]
    compressed = b"".join(chunks)
    if len(compressed) != manifest["compressed_bytes"]:
        raise ValueError("Compressed byte count mismatch")
    if hashlib.sha256(compressed).hexdigest() != manifest["compressed_sha256"]:
        raise ValueError("Compressed SHA256 mismatch")
    # Bound decompression to the manifest claim plus one byte to reject oversized output.
    # GzipFile supports concatenated gzip members while preventing unbounded expansion.
    with gzip.GzipFile(fileobj=io.BytesIO(compressed), mode="rb") as stream:
        data = stream.read(manifest["uncompressed_bytes"] + 1)
    if len(data) != manifest["uncompressed_bytes"]:
        raise ValueError("Uncompressed byte count mismatch")
    if hashlib.sha256(data).hexdigest() != manifest["uncompressed_sha256"]:
        raise ValueError("Uncompressed SHA256 mismatch")
    if not data.lstrip().startswith((b"#", b"o ", b"g ", b"v ", b"mtllib ")):
        raise ValueError("Decompressed payload does not resemble OBJ")
    return {"name": name, "parts": count, "compressed_bytes": len(compressed), "obj_bytes": len(data)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    args = parser.parse_args()
    print(json.dumps(verify(args.manifest), ensure_ascii=False))


if __name__ == "__main__":
    main()
