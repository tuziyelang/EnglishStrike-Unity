#!/usr/bin/env python3
"""Read-only offline mesh/UV validation before importing licensed OBJ/GLB assets.

Usage: python tools/audit_mesh.py path/to/asset.obj [more assets...]
Requires numpy and trimesh. Does not validate material licensing or Unity imports.
"""
import argparse
import json
from pathlib import Path

import numpy as np
import trimesh


def audit(path):
    scene = trimesh.load(str(path), force="scene", process=False)
    results = []
    for name, mesh in scene.geometry.items():
        if not isinstance(mesh, trimesh.Trimesh):
            continue
        vertices = np.asarray(mesh.vertices)
        faces = np.asarray(mesh.faces)
        issues = []
        if not len(vertices) or not len(faces):
            issues.append("empty geometry")
        if not np.isfinite(vertices).all():
            issues.append("nonfinite vertex positions")
        valid_faces = bool(len(faces)) and not (np.any(faces < 0) or np.any(faces >= len(vertices)))
        if len(faces) and not valid_faces:
            issues.append("out-of-range face indices")
        if valid_faces and np.isfinite(vertices).all():
            tri = vertices[faces]
            twice_area = np.linalg.norm(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]), axis=1)
            if np.any(twice_area <= 1e-12):
                issues.append("degenerate geometry triangles")
        uv = getattr(mesh.visual, "uv", None)
        if uv is None:
            issues.append("missing UV0")
        else:
            uv = np.asarray(uv)
            if uv.shape != (len(vertices), 2) or not np.isfinite(uv).all():
                issues.append("invalid UV0 array")
            elif valid_faces:
                t = uv[faces]
                twice_uv_area = (t[:, 1, 0] - t[:, 0, 0]) * (t[:, 2, 1] - t[:, 0, 1]) - (t[:, 1, 1] - t[:, 0, 1]) * (t[:, 2, 0] - t[:, 0, 0])
                if np.any(np.abs(twice_uv_area) <= 1e-12):
                    issues.append("collapsed UV triangles")
        results.append({"mesh": name, "vertices": len(vertices), "triangles": len(faces), "issues": issues})
    if not results:
        results.append({"mesh": None, "issues": ["no triangle meshes"]})
    return {"file": str(path), "meshes": results, "pass": all(not item["issues"] for item in results)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", nargs="+", type=Path)
    args = parser.parse_args()
    reports = []
    for path in args.files:
        try:
            reports.append(audit(path))
        except Exception as exc:
            reports.append({"file": str(path), "pass": False, "error": str(exc)})
    print(json.dumps(reports, indent=2, ensure_ascii=False))
    return 0 if all(report["pass"] for report in reports) else 1


if __name__ == "__main__":
    raise SystemExit(main())
