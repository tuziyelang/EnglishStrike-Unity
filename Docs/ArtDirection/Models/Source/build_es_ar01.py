"""English Strike ES-AR01: original hard-surface 3D modeling prototype.
Creates independent editable GLB meshes. Units: meters. Forward = -X; +Z up.
Licensed for this project. Not a functioning physical weapon.
"""
import math
import json
import os
from pathlib import Path
import numpy as np
import trimesh
from shapely.geometry import Polygon
from shapely.ops import triangulate
from trimesh.visual.material import PBRMaterial
from trimesh.visual.texture import TextureVisuals

ROOT = Path('/mnt/data')
scene = trimesh.Scene()
mat_settings = {
 'CeramicWhite':dict(baseColorFactor=[218,230,234,255], metallicFactor=.35,roughnessFactor=.37),
 'CleanWhite':dict(baseColorFactor=[243,246,244,255], metallicFactor=.28,roughnessFactor=.31),
 'Graphite':dict(baseColorFactor=[27,36,45,255],metallicFactor=.75,roughnessFactor=.36),
 'Titanium':dict(baseColorFactor=[94,113,127,255],metallicFactor=.86,roughnessFactor=.28),
 'Rubber':dict(baseColorFactor=[30,36,39,255],metallicFactor=.06,roughnessFactor=.85),
 'EnergyBlue':dict(baseColorFactor=[13,123,252,255],emissiveFactor=[.012,.23,.95],metallicFactor=.25,roughnessFactor=.25),
 'Orange':dict(baseColorFactor=[238,113,27,255],emissiveFactor=[.5,.16,.015],metallicFactor=.4,roughnessFactor=.38),
 'LensGlass':dict(baseColorFactor=[22,113,145,255],metallicFactor=.7,roughnessFactor=.18),
}
materials={name:PBRMaterial(name=name,**kw) for name,kw in mat_settings.items()}
parts=[]

def add(name, mesh, mat, layer='model'):
    mesh=mesh.copy(); mesh.visual=TextureVisuals(material=materials[mat]); mesh.metadata['materialName']=mat
    scene.add_geometry(mesh, geom_name=name, node_name=name)
    parts.append((name,mat,len(mesh.faces),layer)); return mesh

def box(name, center, size, mat):
    mesh=trimesh.creation.box(extents=size);mesh.apply_translation(center);return add(name,mesh,mat)

def prism(name, outline, thickness, mat, yc=0):
    # Irregular closed 2D armor-panel contours extruded into solid 3D volume.
    poly=Polygon(outline)
    if not poly.is_valid: raise ValueError(f'{name}: invalid outline')
    outline=list(poly.exterior.coords)[:-1]
    xs={tuple(np.round(v,7)):i for i,v in enumerate(outline)}
    vertices=[]
    for y in (yc-thickness/2,yc+thickness/2):
        vertices.extend([(x,y,z) for x,z in outline])
    faces=[]
    # Concave-safe triangulation, including any Steiner vertices triangulate produces.
    for tri in triangulate(poly):
        if not poly.covers(tri.representative_point()):continue
        coords=list(tri.exterior.coords)[:-1]; indices=[]
        for x,z in coords:
            key=tuple(np.round([x,z],7))
            if key not in xs:
                xs[key]=len(vertices)//2
                raise ValueError(f'{name}: unexpected Steiner vertex')
            indices.append(xs[key])
        faces.append(indices[::-1]);faces.append([i+len(outline) for i in indices])
    n=len(outline)
    for i in range(n):
        j=(i+1)%n
        faces.extend([[i,j,j+n],[i,j+n,i+n]])
    mesh=trimesh.Trimesh(vertices=np.array(vertices),faces=np.array(faces),process=True)
    trimesh.repair.fix_normals(mesh)
    return add(name,mesh,mat)

def cylinder(name, x, y, z, r, length, mat, direction=(1,0,0), sections=24):
    vec=np.array(direction,dtype=float);vec/=np.linalg.norm(vec)
    cen=np.array([x,y,z],dtype=float)
    mesh=trimesh.creation.cylinder(radius=r,height=length,sections=sections)
    transform=trimesh.geometry.align_vectors([0,0,1],vec)
    mesh.apply_transform(transform);mesh.apply_translation(cen)
    return add(name,mesh,mat)

def edge(name,a,b,r,mat):
    a,b=np.array(a),np.array(b);d=b-a
    return cylinder(name,*((a+b)*.5),r,float(np.linalg.norm(d)),mat,d)

# Silhouette from user-confirmed original reference (white armor, blue energy).
prism('AR01_Frame_Chassis',[(-.2,1.00),(-.125,1.181),(.147,1.18),(.231,1.114),(.241,.962),(.118,.933),(-.062,.942)],.112,'Graphite')
prism('AR01_Ceramic_UpperShell',[(-.155,1.11),(-.121,1.194),(.108,1.198),(.198,1.128),(.162,1.064),(-.045,1.06)],.119,'CeramicWhite')
for side in (-1,1):
    suffix='L' if side==-1 else 'R'
    prism(f'AR01_Receiver_Armor_{suffix}',[(-.098,1.075),(-.042,1.145),(.120,1.141),(.170,1.087),(.105,.985),(-.060,1.000)],.007,'CleanWhite',yc=side*.064)
    prism(f'AR01_Foreend_WhiteShell_{suffix}',[(-.397,1.113),(-.345,1.161),(-.20,1.164),(-.165,1.118),(-.202,1.046),(-.369,1.046)],.008,'CeramicWhite',yc=side*.08)
    prism(f'AR01_Stock_WhiteBrace_{suffix}',[(.32,1.011),(.43,1.043),(.467,.936),(.419,.893),(.387,.946)],.01,'CleanWhite',yc=side*.050)
    prism(f'AR01_Magazine_SidePlate_{suffix}',[(-.106,.908),(-.018,.888),(.018,.753),(-.107,.766)],.005,'Titanium',yc=side*.044)
    prism(f'AR01_GripPlate_{suffix}',[(.143,.96),(.197,.93),(.235,.810),(.216,.770),(.166,.791),(.137,.875)],.007,'Graphite',yc=side*.048)
# Foreend is a continuous octagonal multi-section extrusion, not a chain of boxes.
rings=[(-.421,.054,.056,1.072),(-.348,.066,.072,1.084),(-.239,.073,.078,1.083),(-.16,.070,.074,1.088)]
verts=[]
for x,hy,hz,zc in rings:
    for yy,zz in [(-1,-.60),(-1,.65),(-.60,1),(.60,1),(1,.65),(1,-.60),(.60,-1),(-.60,-1)]:
        verts.append([x,yy*hy,zc+zz*hz])
faces=[]
for i in range(len(rings)-1):
    for k in range(8):
        j=(k+1)%8
        faces.extend([[i*8+k,(i+1)*8+k,(i+1)*8+j],[i*8+k,(i+1)*8+j,i*8+j]])
for i in range(1,7):faces.append([0,i,i+1]);faces.append([24,24+i+1,24+i])
mesh=trimesh.Trimesh(vertices=verts,faces=faces,process=True);trimesh.repair.fix_normals(mesh)
add('AR01_Octagonal_Handguard_Body',mesh,'Graphite')
prism('AR01_Stock_Exoskeleton',[(.21,1.10),(.325,1.15),(.484,1.138),(.512,1.095),(.509,.942),(.470,.906),(.414,.967),(.32,1.036),(.235,1.022)],.095,'Graphite')
prism('AR01_Stock_Ceramic_Crown',[(.281,1.147),(.333,1.171),(.476,1.156),(.492,1.129),(.460,1.088),(.326,1.095)],.103,'CleanWhite')
box('AR01_Stock_PaddedEnd',(.527,0,1.037),(.029,.126,.228),'Rubber')
box('AR01_Stock_EndTrim',(.498,0,1.038),(.023,.132,.239),'CeramicWhite')
prism('AR01_Grip_Internal',[(.117,.98),(.181,.978),(.24,.812),(.211,.75),(.155,.764),(.109,.895)],.090,'Rubber')
prism('AR01_MagazineMain',[(-.105,.959),(-.02,.94),(.030,.753),(-.013,.715),(-.124,.748)],.086,'Graphite')
box('AR01_MagazineEndplate',(-.05,0,.723),(.142,.103,.027),'Titanium')
for i,(a,b) in enumerate([((.042,0,.963),(.073,0,.875)),((.073,0,.875),(.148,0,.875)),((.148,0,.875),(.159,0,.96))]):edge(f'AR01_TriggerGuard_{i}',a,b,.007,'Graphite')
box('AR01_Rail_Main',(-.074,0,1.205),(.424,.096,.025),'Graphite')
for k in range(22):box(f'AR01_TopRailRib_{k}',(-.261+k*.019,0,1.222),(.012,.087,.011),'Titanium')
box('AR01_HoloOptic_Base',(.026,0,1.251),(.123,.085,.046),'Titanium')
box('AR01_HoloOptic_Housing',(.01,0,1.291),(.090,.091,.061),'Graphite')
box('AR01_HoloOptic_Hood',(.01,0,1.332),(.10,.099,.012),'CeramicWhite')
box('AR01_HoloOptic_Lens',(-.036,0,1.298),(.007,.071,.042),'LensGlass')
cylinder('AR01_Barrel',-.419,0,1.074,.027,.245,'Graphite')
cylinder('AR01_Barrel_CoolingSleeve',-.487,0,1.074,.037,.118,'Titanium')
cylinder('AR01_Muzzle_OuterCage',-.546,0,1.074,.044,.079,'Graphite')
cylinder('AR01_Muzzle_BlueRing',-.587,0,1.074,.044,.008,'EnergyBlue')
cylinder('AR01_Muzzle_DarkInner',-.593,0,1.074,.022,.008,'Graphite')
box('AR01_UnderbarrelSupport',(-.294,0,.984),(.289,.100,.043),'Graphite')
box('AR01_Underbarrel_HeatSink',(-.292,0,.951),(.189,.074,.022),'Titanium')
for side in (-1,1):
    for k,x in enumerate([-.359,-.306,-.256,-.211]):
        box(f'AR01_HandguardVent_{side}_{k}',(x,side*.085,1.115),(.023,.006,.016),'Graphite')
    box(f'AR01_Handguard_EnergyRail_{side}',(-.295,side*.087,1.078),(.139,.009,.014),'EnergyBlue')
    box(f'AR01_Receiver_EnergyRail_{side}',(.0,side*.072,1.059),(.119,.009,.014),'EnergyBlue')
    box(f'AR01_Stock_EnergyRail_{side}',(.414,side*.055,1.109),(.076,.009,.012),'EnergyBlue')
    box(f'AR01_Safety_AmberMarker_{side}',(.115,side*.073,.999),(.031,.008,.012),'Orange')
    for k in range(8):
        box(f'AR01_GripKnurl_{side}_{k}',(.150+k*.011,side*.054,.822+k*.014),(.006,.005,.02),'Titanium')
        box(f'AR01_MagazineRib_{side}_{k}',(-.106+k*.014,side*.048,.827),(.008,.004,.069),'Graphite')
    for k,x in enumerate([-.037,.064,.136]):
        cylinder(f'AR01_ReceiverFastener_{side}_{k}',x,side*.073,1.022,.008,.006,'Titanium',(0,1,0))
    for k,x in enumerate([-.34,-.24]):
        cylinder(f'AR01_HandguardFastener_{side}_{k}',x,side*.088,1.064,.009,.007,'Titanium',(0,1,0))

export_path=ROOT/'ES_AR01_SciFi_Rifle_HardSurface_Prototype_v1.glb'
data=scene.export(file_type='glb')
export_path.write_bytes(data)
report={
 'output_file':str(export_path),'size_bytes':len(data),'geometry_count':len(scene.geometry),
 'face_count':int(sum(len(m.faces) for m in scene.geometry.values())),'materials':list(materials),
 'length_m_estimate':1.13,'source':'user-confirmed ES-AR01 concept art 2026-10-19',
 'coordinate_system':'Blender-style Z up. Primary forward barrel is -X. Units meters.',
 'status':'Actual GLB multi-mesh prototype, no rig/animation, no Unity compilation/runtime tests.',
 'production_limits':'Geometric hard-surface prototype. Procedural edges are less polished than concept art.'}
try:
 loaded=trimesh.load(export_path,force='scene')
 report['roundtrip']={'ok':True,'meshes':len(loaded.geometry),'triangles':sum(len(m.faces) for m in loaded.geometry.values())}
except Exception as e:report['roundtrip']={'ok':False,'error':str(e)}
(ROOT/'ES_AR01_Rifle_Model_Report.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
print(json.dumps(report,indent=2,ensure_ascii=False))