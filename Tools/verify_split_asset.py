#!/usr/bin/env python3
"""Verify staged split gzip OBJ packs before attempting Unity import."""
import argparse
import gzip
import io
import hashlib
import json
import math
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
    chunks = []
    for i in range(1, count + 1):
        path = manifest_path.parent / f"{name}.obj.gz.part{i:02d}"
        chunks.append(path.read_bytes())
        if not chunks[-1] or len(chunks[-1]) > part_size or (i < count and len(chunks[-1]) != part_size):
            raise ValueError(f"Unexpected part size: {path.name}")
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
    # Validate face vertex references instead of accepting arbitrary "f" tokens.
    # OBJ indices are 1-based; negative indices refer to vertices already defined.
    vertices = 0
    faces = 0
    for line in data.splitlines():
        fields = line.split(b"#", 1)[0].split()
        if not fields:
            continue
        if fields[0] == b"v":
            if len(fields) < 4:
                raise ValueError("Invalid OBJ vertex record")
            try:
                coordinates = [float(value) for value in fields[1:4]]
            except ValueError as exc:
                raise ValueError("Invalid OBJ vertex coordinates") from exc
            if not all(math.isfinite(value) for value in coordinates):
                raise ValueError("Non-finite OBJ vertex coordinates")
            vertices += 1
        elif fields[0] == b"f":
            if len(fields) < 4:
                raise ValueError("Invalid OBJ face record")
            for token in fields[1:]:
                components = token.split(b"/")
                # OBJ corners are v, v/vt, v//vn or v/vt/vn.
                # Reject malformed extra separators and non-numeric optional indices.
                if (len(components) > 3 or
                    (len(components) == 2 and not components[1]) or
                    (len(components) == 3 and not components[2]) or
                    any(not re.fullmatch(rb"[+-]?[0-9]+", component)
                        for component in components[1:] if component) or
                    any(int(component) == 0 for component in components[1:] if component)):
                    raise ValueError("Invalid OBJ face corner")
                index_text = components[0]
                if not re.fullmatch(rb"[+-]?[0-9]+", index_text):
                    raise ValueError("Invalid OBJ face index")
                index = int(index_text)
                if index == 0 or (index > 0 and index > vertices) or (index < 0 and -index > vertices):
                    raise ValueError("OBJ face references missing vertex")
            faces += 1
    if not vertices or not faces:
        raise ValueError("OBJ has no vertex or face records")
    return {"name": name, "parts": count, "compressed_bytes": len(compressed), "obj_bytes": len(data)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    args = parser.parse_args()
    print(json.dumps(verify(args.manifest), ensure_ascii=False))


if __name__ == "__main__":
    main()
