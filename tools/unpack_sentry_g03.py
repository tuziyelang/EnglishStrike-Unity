#!/usr/bin/env python3
"""Verify the archived Blender OBJ candidate; extract only on explicit request."""
from __future__ import annotations

import argparse
import gzip
import hashlib
import os
from pathlib import Path

ARCHIVE_SHA256 = "66c27640fc6138b059d1bcb6119d6b0f7d7fa191c145a72754155025efd3fd4b"
OBJ_SHA256 = "74cf092a4a129d1eaa07244ba8e23c29c55ee440739325bb707aca4efa17d7a2"
RELATIVE_ARCHIVE = Path("Assets/EnglishStrike/ArtSource/Combat/Candidates/ES_Sentry_G03_export.obj.gz")


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def verify_payload(archive: bytes, expected_archive: str, expected_obj: str) -> bytes:
    if sha256(archive) != expected_archive:
        raise ValueError("Archive SHA256 mismatch; refusing to extract")
    obj = gzip.decompress(archive)
    if sha256(obj) != expected_obj:
        raise ValueError("OBJ SHA256 mismatch; refusing to extract")
    if b"mtllib ES_Sentry_G03_export.mtl" not in obj[:256]:
        raise ValueError("Unexpected OBJ material reference")
    return obj


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--extract", action="store_true", help="Write verified OBJ beside archive")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    archive_path = root / RELATIVE_ARCHIVE
    obj_path = archive_path.with_suffix("")
    mtl_path = obj_path.with_suffix(".mtl")
    if not mtl_path.is_file():
        raise SystemExit(f"Missing companion MTL: {mtl_path}")
    obj = verify_payload(archive_path.read_bytes(), ARCHIVE_SHA256, OBJ_SHA256)
    print(f"Verified Blender OBJ candidate: {len(obj)} bytes, sha256={OBJ_SHA256}")
    if not args.extract:
        print("No files written. Add --extract to create the Unity-importable OBJ.")
        return 0
    if obj_path.exists():
        if sha256(obj_path.read_bytes()) != OBJ_SHA256:
            raise SystemExit(f"Refusing to overwrite modified OBJ: {obj_path}")
        print("Verified OBJ already exists; no changes made.")
        return 0
    tmp_path = obj_path.with_suffix(".obj.tmp")
    try:
        tmp_path.write_bytes(obj)
        os.replace(tmp_path, obj_path)
    finally:
        if tmp_path.exists():
            tmp_path.unlink()
    print(f"Extracted: {obj_path}; Unity Editor can now import this OBJ and its MTL.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
