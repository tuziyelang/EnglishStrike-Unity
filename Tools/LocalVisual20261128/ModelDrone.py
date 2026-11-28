"""Build the original patrol drone mesh. Coordinates are Blender metres, Z up."""
from math import pi
from pathlib import Path
import json
import sys

import bpy
from mathutils import Vector

dest = Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
palette = {}


def material(name, color, metal, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    palette[name] = dict(name=name, color=mat.diffuse_color[:], metallic=metal, roughness=roughness)
    return mat


body = material("Dark ceramic", (.14, .159, .149), .30, .42)
metal = material("Tumbled aluminium", (.32, .36, .37), .82, .28)
mechanical = material("Black anodized", (.055, .065, .068), .65, .30)
rubber = material("Vibration damper", (.035, .038, .038), .02, .66)
label = material("Muted safety tan", (.65, .37, .115), .1, .46)
lens = material("Optical coating", (.095, .23, .218), .28, .16)


def finish(obj, name, mat, bevel):
    obj.name = name
    obj.data.materials.append(mat)
    if bevel:
        mod = obj.modifiers.new("Machined edge", "BEVEL")
        mod.width, mod.segments = bevel, 3
        mod = obj.modifiers.new("Face weighted normals", "WEIGHTED_NORMAL")
        mod.keep_sharp = True
    return obj


def block(name, p, size, mat, bevel=.012):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p)
    obj = bpy.context.object
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, mat, bevel)


def tube(name, a, b, radius, mat, sides=16, bevel=.003):
    a, b = Vector(a), Vector(b)
    direction = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=direction.length, location=(a+b)*.5)
    obj = bpy.context.object
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    return finish(obj, name, mat, bevel)


def ring(name, p, radius, section, mat):
    bpy.ops.mesh.primitive_torus_add(major_segments=36, minor_segments=8, location=p,
                                   major_radius=radius, minor_radius=section)
    return finish(bpy.context.object, name, mat, 0)


block("Central monocoque", (0, 0, .00), (.40, .65, .16), body, .067)
block("Vented underside", (0, .02, -.078), (.34, .54, .115), mechanical, .035)
block("Top access plate", (0, .014, .095), (.34, .44, .03), metal, .012)
block("Identification strip", (0, -.09, .113), (.23, .061, .009), label, .004)
for x in (-.14, .14):
    for y in (-.17, .20):
        tube("Recessed fastener", (x,y,.111), (x,y,.115), .009, mechanical, 8, .0007)
for i in range(8):
    block("Cooling fin", (0, .22 - i*.034, -.143), (.22,.014,.024), metal, .005)
for x in (-.145, .145):
    tube("Chassis shock post", (x,.10,-.105), (x,.10,-.22), .020, rubber)
    tube("Skid", (x,-.24,-.22), (x,.28,-.22), .015, mechanical)
tube("Gimbal pivot", (-.156,-.24,-.097), (.156,-.24,-.097), .054, mechanical)
block("Stabilized camera head", (0,-.292,-.096), (.23,.17,.132), body, .028)
for x, radius in [(-.055,.047),(.063,.026)]:
    tube("Sensor bezel", (x,-.364,-.096), (x,-.395,-.096), radius, metal, 28)
    tube("Recessed glass", (x,-.394,-.096), (x,-.399,-.096), radius*.77, lens, 24)

for index, (x,y) in enumerate(((-.52,-.37),(.52,-.37),(-.52,.39),(.52,.39))):
    sign = -1 if x < 0 else 1
    tube("Composite arm", (sign*.15,y*.46,.024), (x,y,.058), .035, mechanical, 10)
    tube("Arm brace", (sign*.14,y*.68,-.047), (x,y,.055), .016, metal, 12)
    tube("Motor base", (x,y,.028), (x,y,.139), .063, metal, 28)
    ring("Rotor guard", (x,y,.153), .208, .014, body)
    ring("Rotor guard lower edge", (x,y,.109), .201, .009, mechanical)
    for dx, dy in ((-.183,0),(.183,0),(0,-.183),(0,.183)):
        tube("Guard strut", (x,y,.079), (x+dx,y+dy,.120), .007, metal, 10)
    pivot = bpy.data.objects.new(f"RotorPivot_{index}", None)
    bpy.context.collection.objects.link(pivot)
    pivot.location = (x,y,.153)
    for blade in (-1,1):
        obj = block("Pitched carbon blade", (0,0,0), (.178,.031,.008), mechanical, .006)
        obj.parent = pivot
        obj.location = (blade*.093,blade*.011,0)
        obj.rotation_euler.x = blade*.22
        stripe = block("Blade tip", (0,0,0), (.027,.022,.008), label, .004)
        stripe.parent = pivot
        stripe.location = (blade*.165,blade*.011,.003)
    spinner = tube("Spinner", (0,0,0), (0,0,.031), .031, metal, 20)
    spinner.parent = pivot
    spinner.location = (0,0,.011)
    ring("Motor collar", (x,y,.13), .058, .008, label)

bpy.ops.export_scene.fbx(filepath=str(dest / "Drone0.fbx"), object_types={"MESH","EMPTY"},
                        add_leaf_bones=False, use_mesh_modifiers=True, axis_forward="-Z", axis_up="Y")
(dest / "Drone-materials.json").write_text(json.dumps({"entries": list(palette.values())}, indent=2))
