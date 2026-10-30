#!/usr/bin/env python3
"""Offline verification of the *actual* Blender G03 rev11 GLB + mobile PNG.
No Unity, API, network, AI generation, or paid build is invoked.
Usage: python3 tools/verify-g03-rev11.py exported-rev11.glb normal256.png
"""
import hashlib
import json
import pathlib
import struct
import sys

EXPECTED_PNG_SHA = "04a8e10311df59e6db795235c3b368200fbcb631c56a461e2ecf5da077b69a95"
EXPECTED_TRIANGLES = 50304
EXPECTED_MESHES = 274
EXPECTED_NORMAL_MATERIALS = 9
PNG_SIG = b"\x89PNG\r\n\x1a\n"

def verify(glb_path, png_path):
    png = pathlib.Path(png_path).read_bytes()
    assert len(png) == 103807, "Unexpected mobile normal map size"
    assert hashlib.sha256(png).hexdigest() == EXPECTED_PNG_SHA, "Normal map SHA mismatch"
    assert png[:8] == PNG_SIG, "Normal map is not PNG"
    assert struct.unpack_from(">II", png, 16) == (256, 256), "Wrong mobile PNG resolution"
    data = pathlib.Path(glb_path).read_bytes()
    magic, version, size = struct.unpack_from("<4sII", data, 0)
    assert magic == b"glTF" and version == 2 and size == len(data), "Invalid GLB header"
    length, kind = struct.unpack_from("<I4s", data, 12)
    assert kind == b"JSON", "GLB JSON chunk missing"
    gltf = json.loads(data[20:20 + length])
    meshes = gltf["meshes"]
    triangles = sum(gltf["accessors"][p["indices"]]["count"] // 3
                    for m in meshes for p in m["primitives"])
    assert triangles == EXPECTED_TRIANGLES, f"Triangle regression: {triangles}"
    assert len(meshes) == EXPECTED_MESHES, "Unexpected mesh count"
    uv_meshes = sum(all("TEXCOORD_0" in p["attributes"] for p in m["primitives"])
                    for m in meshes)
    assert uv_meshes == EXPECTED_MESHES, f"Missing UVs: {uv_meshes}/{len(meshes)}"
    materials = gltf["materials"]
    normal_mats = [m["name"] for m in materials if "normalTexture" in m]
    assert len(normal_mats) == EXPECTED_NORMAL_MATERIALS, "Normal map material loss"
    for m in materials:
        if "normalTexture" in m:
            tex = gltf["textures"][m["normalTexture"]["index"]]
            image = gltf["images"][tex["source"]]
            assert image["mimeType"] == "image/png", "Unexpected normal map encoding"
            assert image.get("bufferView") is not None, "Normal map is external"
    return {
        "glb_bytes": len(data), "meshes": len(meshes), "triangles": triangles,
        "uv_meshes": uv_meshes, "normal_materials": normal_mats,
        "embedded_png_images": len(gltf.get("images", [])),
        "mobile_png_bytes": len(png), "mobile_png_sha256": EXPECTED_PNG_SHA,
        "unity_import_tested": False, "android_tested": False
    }

if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    print(json.dumps(verify(sys.argv[1], sys.argv[2]), ensure_ascii=False, indent=2))
