"""Reduce the million-triangle source tree with independent bark and canopy budgets."""
import json
import sys
from pathlib import Path

import bpy
import numpy as np

source, output = map(Path, sys.argv[sys.argv.index("--") + 1:])
data = json.loads((source / "tree.gltf").read_text())
buffer = (source / data["buffers"][0]["uri"]).read_bytes()


def read(index, dimensions, dtype):
    a = data["accessors"][index]
    b = data["bufferViews"][a["bufferView"]]
    dtype = np.dtype(dtype)
    return np.ndarray((a["count"], dimensions), dtype=dtype, buffer=buffer,
                      offset=b.get("byteOffset", 0) + a.get("byteOffset", 0),
                      strides=(b.get("byteStride", dtype.itemsize * dimensions), dtype.itemsize))


for lod in range(3):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for part in data["meshes"][0]["primitives"]:
        mat_index = part["material"]
        name = data["materials"][mat_index]["name"]
        att = part["attributes"]
        pos = read(att["POSITION"], 3, "<f4")
        uv = read(att["TEXCOORD_0"], 2, "<f4")
        dtype = {5123: "<u2", 5125: "<u4"}[data["accessors"][part["indices"]]["componentType"]]
        faces = read(part["indices"], 1, dtype).reshape(-1, 3)
        if mat_index == 1:
            rng = np.random.default_rng(2191)
            count = (15500, 6500, 2600)[lod]
            sample = rng.choice(len(faces), count, replace=False)
            tri = pos[faces[sample]]
            center = tri.mean(axis=1)
            axes = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
            axes /= np.maximum(1e-9, np.linalg.norm(axes, axis=1, keepdims=True))
            angle = rng.uniform(0, np.pi * 2, (count, 1))
            on_x = np.column_stack((np.cos(angle[:, 0]), np.zeros(count), np.sin(angle[:, 0])))
            on_y = np.cross(axes, on_x)
            on_y /= np.maximum(1e-9, np.linalg.norm(on_y, axis=1, keepdims=True))
            on_x = np.cross(on_y, axes)
            halfwidth = rng.uniform(.065, .115, (count, 1)) * (1 + .16 * lod)
            halfheight = halfwidth * 1.8
            x, y = on_x * halfwidth, on_y * halfheight
            pos = np.stack((center-x-y, center+x-y, center+x+y, center-x+y), axis=1).reshape(-1,3)
            index = np.arange(count * 4).reshape(-1,1) [::4]
            faces = (index + np.array([[0,1,2,0,2,3]])).reshape(-1,3)
            sample_atlas = rng.integers(0, 5, count)
            bounds = np.asarray([[.010,.150],[.152,.325],[.331,.487],[.507,.661],[.682,.828]])[sample_atlas]
            low, high = bounds[:,0], bounds[:,1]
            atlas_low, atlas_high = np.full(count,.49), np.full(count,.995)
            uv = np.stack((np.column_stack((low,atlas_low)),np.column_stack((high,atlas_low)),
                 np.column_stack((high,atlas_high)),np.column_stack((low,atlas_high))), axis=1).reshape(-1,2)
            uv[:,1] = 1 - uv[:,1]
        elif mat_index == 2:
            xyz = pos[faces]
            areas = np.linalg.norm(np.cross(xyz[:, 1] - xyz[:, 0], xyz[:, 2] - xyz[:, 0]), axis=1)
            budget = (15500, 8100, 3600)[lod]
            keep = np.argpartition(areas, -budget)[-budget:]
            faces = faces[keep]
        used, remapped = np.unique(faces, return_inverse=True)
        pos = pos[used][:, [0, 2, 1]].copy()
        pos[:, 1] *= -1
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(pos.tolist(), [], remapped.reshape(-1, 3).tolist())
        mesh.update()
        uvs = np.asarray(uv[faces.reshape(-1)]).copy()
        uvs[:, 1] = 1 - uvs[:, 1]
        mesh.uv_layers.new().data.foreach_set("uv", uvs.reshape(-1))
        material = bpy.data.materials.new(name)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        if mat_index == 0:
            bpy.context.view_layer.objects.active = obj
            mod = obj.modifiers.new("Bark simplification", "DECIMATE")
            mod.ratio = (.37, .18, .085)[lod]
            bpy.ops.object.modifier_apply(modifier=mod.name)
        for poly in obj.data.polygons:
            poly.use_smooth = True
        print(f"ES_TREE: LOD{lod} {name} {len(obj.data.polygons)} triangles")
    bpy.ops.export_scene.fbx(filepath=str(output / f"Tree{lod}.fbx"), object_types={"MESH"},
                             use_mesh_modifiers=True, axis_forward="-Z", axis_up="Y")

entries = []
for suffix in ("", "_leaves", "_branches"):
    stem = "island_tree_02" + suffix
    color = stem + ("_diff_island_tree_02_leaves_alpha.png" if suffix == "_leaves" else "_diff.png")
    entries.append(dict(name=stem, color=[1,1,1,1], colorMap="Tree-" + color,
                        normalMap="Tree-" + stem + "_nor_gl.png", metallic=0, roughness=.78))
(output / "Tree-materials.json").write_text(json.dumps({"entries": entries}, indent=2))
