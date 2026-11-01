#!/usr/bin/env python3
"""Offline structural verification for actual rev7 Blender utility-detail OBJ."""
from pathlib import Path
from math import sqrt
import json

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Assets/EnglishStrike/ArtSource/WuhanArchitecture/ShopfrontRev6Native/"
obj = (SRC / "ES_Wuhan_Shopfront_R7_Details.obj").read_text(encoding="utf-8")
mtl = (SRC / "ES_Wuhan_Shopfront_R7_Details.mtl").read_text(encoding="utf-8")
manifest = json.loads((SRC / "ES_Wuhan_Shopfront_R7_Details.manifest.json").read_text(encoding="utf-8"))
vertices, faces, names, materials = [], [], [], []
for line in obj.splitlines():
    parts = line.split()
    if not parts: continue
    if parts[0] == "v":
        assert len(parts) == 4
        vertices.append(tuple(map(float, parts[1:])))
    elif parts[0] == "f":
        assert len(parts) == 4, "Expected triangulated OBJ"
        face = tuple(map(int, parts[1:]))
        assert all(1 <= i <= len(vertices) for i in face), "Invalid vertex index"
        faces.append(face)
    elif parts[0] == "o":
        names.append(parts[1])
    elif parts[0] == "usemtl":
        materials.append(parts[1])
    elif parts[0] == "mtllib":
        assert parts[1] == "ES_Wuhan_Shopfront_R7_Details.mtl"
assert len(vertices) == manifest["geometry"]["vertices"] == 324
assert len(faces) == manifest["geometry"]["triangles"] == 560
assert len(names) == manifest["geometry"]["objects"] == 6
assert len(set(materials)) == manifest["geometry"]["materials"] == 4
assert len(set(names)) == len(names)
for name in set(materials):
    assert ("newmtl " + name) in mtl
for face in faces:
    a, b, c = (vertices[i - 1] for i in face)
    u = [b[k] - a[k] for k in range(3)]
    v = [c[k] - a[k] for k in range(3)]
    cross = (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
    assert sqrt(sum(t*t for t in cross)) > 1e-7, "Degenerate face"
print("PASS: real Blender rev7 OBJ — 324 vertices, 560 nondegenerate triangles, 6 objects, 4 materials")
