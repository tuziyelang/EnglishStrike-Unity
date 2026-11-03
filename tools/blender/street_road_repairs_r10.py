"""Optional Blender 5.2 street-surface repair detail. Not a Unity integration or visual approval.
Run only on the existing English Strike shopfront R9 Blender scene.
Adds reversible, named shallow mesh overlays; never edits original road mesh.
"""
import bpy, math, random
from mathutils import Vector
rng = random.Random(1103)
scene = bpy.context.scene
roads = [o for o in bpy.data.objects if "Road" in o.name and o.type == "MESH"]
road = next((o for o in roads if "Asphalt" in o.name), roads[0] if roads else None)
if road is None:
    raise RuntimeError("Road geometry not found; refusing to generate unanchored details")
if any(o.name.startswith("ES_R10_RoadRepair_") for o in bpy.data.objects):
    raise RuntimeError("R10 details already exist; avoid duplicate geometry")
def material(name, rgb):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*rgb, 1)
    m.use_nodes = True
    shader = m.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*rgb, 1)
    shader.inputs["Roughness"].default_value = 0.85
    return m
dark = material("ES_R10_Asphalt_Repair", (0.09, 0.105, 0.11))
edge = material("ES_R10_Repair_Edge", (0.16, 0.17, 0.17))
bpy.context.view_layer.update()
bounds = [road.matrix_world @ Vector(c) for c in road.bound_box]
xmin, xmax = min(v.x for v in bounds), max(v.x for v in bounds)
ymin, ymax = min(v.y for v in bounds), max(v.y for v in bounds)
z = max(v.z for v in bounds) + 0.003
if xmax-xmin < 1 or ymax-ymin < 1:
    raise RuntimeError("Road dimensions too small; aborting")
for i in range(16):
    x = rng.uniform(xmin + .35, xmax - .35)
    y = rng.uniform(ymin + .35, ymax - .35)
    radius = rng.uniform(.12, .46)
    pts = [(x+radius*math.cos(j*math.tau/9)*(.78+rng.random()*.38),
            y+radius*.52*math.sin(j*math.tau/9)*(.75+rng.random()*.35), z)
           for j in range(9)]
    mesh = bpy.data.meshes.new("ES_R10_PatchMesh")
    mesh.from_pydata(pts, [], [tuple(range(9))])
    mesh.update()
    obj = bpy.data.objects.new("ES_R10_RoadRepair_%02d" % i, mesh)
    scene.collection.objects.link(obj)
    obj.data.materials.append(dark if i % 3 else edge)
print("Created 16 independent 9-vertex road repair overlays")
