"""Wuhan Huanghelou East Road 86.88m road-surface DETAIL STUDY.
Additive Blender 5.2 scene operation: retains existing SRTM hill mesh (revision 3).
Geometry trace uses OSM way 105570787; all widths, kerb and drains are artist assumptions.
Requires existing WUHAN_SNAKEHILL_TERRAIN_ONLY_518x597m Blender project.
Copyright: OSM contributors (ODbL) + original geometry by EnglishStrike project.
DO NOT claim Wuhan surveyed width/furniture/finished Unity scene.
"""
import bpy, math, random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
SC=bpy.context.scene
terrain=bpy.data.objects["WUHAN_SNAKEHILL_TERRAIN_ONLY_518x597m"]
assert "ES_WuhanEastRoad_20261021" not in bpy.data.collections, "Study already exists"
COL=bpy.data.collections.new("ES_WuhanEastRoad_20261021")
SC.collection.children.link(COL)
rng=random.Random(20261021)
def mat(name,rgba,rough=0.7,metal=0,noise=0):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color=(*rgba,1);m.use_nodes=True
    n=m.node_tree.nodes; bs=n.get("Principled BSDF")
    bs.inputs["Base Color"].default_value=(*rgba,1)
    bs.inputs["Roughness"].default_value=rough
    bs.inputs["Metallic"].default_value=metal
    if noise:
        t=n.new("ShaderNodeTexNoise");t.inputs["Scale"].default_value=noise;t.inputs["Detail"].default_value=3;t.inputs["Roughness"].default_value=.76
        bp=n.new("ShaderNodeBump");bp.inputs["Strength"].default_value=.20;bp.inputs["Distance"].default_value=.018
        m.node_tree.links.new(t.outputs["Fac"],bp.inputs["Height"]);m.node_tree.links.new(bp.outputs["Normal"],bs.inputs["Normal"])
    return m
asphalt=mat("ES_Road_Asphalt_Procedural_Study",(0.080,.083,.083),.60,0,130)
curb=mat("ES_Kerb_AgedConcrete_Procedural",(0.37,.365,.34),.86,0,85)
paving=mat("ES_Paving_GreyStone_Procedural",(0.35,.345,.335),.76,0,95)
paving2=mat("ES_Paving_WarmGrey",(0.405,.40,.385),.82,0,96)
seam=mat("ES_Paving_DeepMortar",(0.12,.115,.109),.95)
metal=mat("ES_Drainage_CastIron",(0.13,.14,.14),.66,.45)
tactile=mat("ES_TactilePaving_TestDesign",(0.42,.35,.19),.82,0,38)
# SRTM sample via actual pre-existing triangle soup, note radar terrain is NOT a survey.
bvh=BVHTree.FromObject(terrain,bpy.context.evaluated_depsgraph_get())
def dem(x,y):
    hit,normal,index,dist=bvh.ray_cast(Vector((x,y,150)),Vector((0,0,-1)))
    if hit is None: raise ValueError("OSM corridor extends outside terrain: "+str((x,y)))
    return hit.z
coords=[(114.2998925,30.5454695),(114.2995223,30.5454749),(114.2991095,30.5455364),(114.2989991,30.5455614)]
centers=[Vector(((lon-114.2976)*96200,-(lat-30.5470)*110540,0)) for lon,lat in coords]
dists=[0.0]
for i in range(1,len(centers)): dists.append(dists[-1]+(centers[i]-centers[i-1]).length)
length=dists[-1]
def at(s):
    s=max(0,min(s,length))
    k=next((j for j in range(len(dists)-1) if dists[j+1]>=s),len(dists)-2)
    q=(s-dists[k])/(dists[k+1]-dists[k])
    p=centers[k].lerp(centers[k+1],q)
    d=(centers[k+1]-centers[k]).normalized()
    n=Vector((-d.y,d.x,0))
    return p,n
def add_mesh(name,vs,fs,materials,inds=None):
    me=bpy.data.meshes.new(name+"Mesh")
    me.from_pydata(vs,[],fs);me.update()
    ob=bpy.data.objects.new(name,me);COL.objects.link(ob)
    for ma in materials:me.materials.append(ma)
    if inds:
        for face,idx in zip(me.polygons,inds):face.material_index=idx
    return ob
# Road ribbon: 3.2m half-width is a DESIGN ASSUMPTION, not measured.
samples=92; widths=[(-5.20,-3.44),(-3.40,3.40),(3.44,5.20)]
names=["ES_Walk_Left_ConceptWidth","ES_Road_OSM105570787_Assumed6p8m","ES_Walk_Right_ConceptWidth"]
surface_mats=[paving,asphalt,paving]
for j,(lo,hi) in enumerate(widths):
    vs=[];fs=[]
    for i in range(samples+1):
        s=i*length/samples;p,n=at(s)
        z=dem(p.x,p.y)+(.07 if j==1 else .18)
        for w in (lo,hi): vs.append((p.x+n.x*w,p.y+n.y*w,z))
    for i in range(samples):fs.append((i*2,i*2+1,(i+1)*2+1,(i+1)*2))
    add_mesh(names[j],vs,fs,[surface_mats[j]])
# Kerbs have physical vertical rise, 0.17 metres. Geometry batched.
for j,sgn in enumerate((-1,1)):
    v=[];f=[]
    for i in range(samples+1):
        s=i*length/samples;p,n=at(s);z=dem(p.x,p.y)
        off=sgn*3.42
        for u,h in [(-.12,.055),(-.12,.22),(.12,.22),(.12,.055)]:
            v.append((p.x+n.x*(off+u),p.y+n.y*(off+u),z+h))
    for i in range(samples):
        for k in range(4):
            a=4*i+k;b=4*i+(k+1)%4
            f.append((a,b,b+4,a+4))
    add_mesh(f"ES_Concrete_Kerb_{j}",v,f,[curb])
# Dedicated paving-cut pattern: one surface mesh per sidewalk, staggered slabs with visible mortar.
for side in (-1,1):
    v=[];f=[];mi=[]
    step=.67;rows=int(length/step)
    for row in range(rows):
        s=(row+.5)*step
        p,n=at(s);z=dem(p.x,p.y)+.188
        d=at(min(length,s+.10))[0]-at(max(0,s-.10))[0];d.normalize()
        for col in range(3):
            w=side*(3.62+col*.47)+((-1)**row)*.025
            loc=p+n*w
            w1=.216 if col<2 else .195; l1=.301
            c=[loc-d*l1-n*w1,loc-d*l1+n*w1,loc+d*l1+n*w1,loc+d*l1-n*w1]
            a=len(v);v.extend([(q.x,q.y,z+.002) for q in c]);f.append((a,a+1,a+2,a+3))
            mi.append(0 if (row+col)%4 else 1)
    add_mesh(f"ES_CutPaving_{'L' if side<0 else 'R'}_Slabs",v,f,[paving,paving2],mi)
# Round cast-iron manhole with real circular outer ring, interior grid: photo styling candidate.
def rod_mesh(name,paths,rad,ma,sides=8):
    vs=[];fs=[]
    for path in paths:
        start=len(vs)
        for idx,pt in enumerate(path):
            pt=Vector(pt);vv=Vector(path[min(len(path)-1,idx+1)])-Vector(path[max(0,idx-1)])
            if vv.length<.001: vv=Vector((0,0,1))
            vv.normalize(); aa=vv.cross(Vector((0,0,1)))
            if aa.length<.02:aa=vv.cross(Vector((0,1,0)))
            aa.normalize();bb=vv.cross(aa).normalized()
            for k in range(sides):
                t=math.tau*k/sides
                vs.append(tuple(pt+rad*(math.cos(t)*aa+math.sin(t)*bb)))
        for idx in range(len(path)-1):
            for k in range(sides):
                a=start+idx*sides+k;b=start+idx*sides+(k+1)%sides
                fs.append((a,b,b+sides,a+sides))
    return add_mesh(name,vs,fs,[ma])
for index,s in enumerate((12.,42.,72.)):
    p,n=at(s);z=dem(p.x,p.y)+.085
    ring=[(p.x+math.cos(q*math.tau/32)*.38,p.y+math.sin(q*math.tau/32)*.38,z) for q in range(33)]
    rods=[ring]
    for k in range(-3,4):
        yy=k*.095
        ww=math.sqrt(max(0.,.35*.35-yy*yy))
        rods.append([(p.x-ww,p.y+yy,z),(p.x+ww,p.y+yy,z)])
    rod_mesh(f"ES_CastIron_DrainCircle_{index}",rods,.021,metal,6)
# Temporary inspection camera at first-person eye height aligned to the actual road direction.
loc,forward=at(4.0)
loc.z=dem(loc.x,loc.y)+1.73
target,_=at(43.0)
target.z=dem(target.x,target.y)+1.58
cam=bpy.data.objects.get("ES_CAM_EastRoad_FPSEye")
if cam is None:
    data=bpy.data.cameras.new("ES_CamData");cam=bpy.data.objects.new("ES_CAM_EastRoad_FPSEye",data);COL.objects.link(cam)
cam.location=loc;cam.rotation_euler=(target-loc).to_track_quat('-Z','Y').to_euler()
cam.data.lens=28
SC.camera=cam
sun=bpy.data.objects.get("ES_LGT_WarmBlueHour")
if sun is None:
    d=bpy.data.lights.new("ES_LGT_WarmBlueHour","SUN")
    sun=bpy.data.objects.new("ES_LGT_WarmBlueHour",d);COL.objects.link(sun)
sun.rotation_euler=(math.radians(36),math.radians(-24),math.radians(38))
sun.data.energy=1.6;sun.data.color=(1.0,.81,.68)
SC.render.engine="BLENDER_EEVEE"
SC.render.resolution_x=960;SC.render.resolution_y=540;SC.render.resolution_percentage=100
SC.world.color=(.25,.28,.32)
SC["ES_road_geo_source"]="OSM way 105570787 (ODbL), lonlat nodes exact, width unverified"
SC["ES_road_geometry_status"]="candidate geometry only; DEM about 30m; no Unity import"
SC["ES_road_design_width"]="temporary asphalt 6.8m and sidewalks 1.8m each, NOT on-site width"
result={'new_objects':len(COL.objects),'measured_osm_trace_m':round(length,2),'triangles':sum(len(o.data.polygons)*2 for o in COL.objects if o.type=='MESH'),'camera':cam.name,'materials':len(bpy.data.materials),'source':'pre-existing 65x73 SRTM terrain plus verified OSM trace','Unity_tested':False,'photo_matched':False}
