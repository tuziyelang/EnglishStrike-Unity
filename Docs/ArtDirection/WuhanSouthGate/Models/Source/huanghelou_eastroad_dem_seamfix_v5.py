"""V5 additive road-grade and terrain-seam correction, applied to road study V4.
Restores physically continuous embankment at DEM/sample boundary; study approximation,
NOT surveyed road grade, landscaping, roadside-furniture placement or Unity render.
The original 65x73 DEM is kept intact.
"""
import bpy,math,random
from mathutils import Vector
from mathutils.bvhtree import BVHTree
s=bpy.context.scene
col=bpy.data.collections["ES_WuhanEastRoad_20261021"]
assert "ES_V5_EmbankmentLeft" not in bpy.data.objects
demobj=bpy.data.objects["WUHAN_SNAKEHILL_TERRAIN_ONLY_518x597m"]
bvh=BVHTree.FromObject(demobj,bpy.context.evaluated_depsgraph_get())
def sample(x,y):
    p,n,i,d=bvh.ray_cast(Vector((x,y,150)),Vector((0,0,-1)))
    if p is None:raise ValueError("outside DEM")
    return p.z
ll=[(114.2998925,30.5454695),(114.2995223,30.5454749),(114.2991095,30.5455364),(114.2989991,30.5455614)]
nodes=[Vector(((lon-114.2976)*96200,-(lat-30.547)*110540,0)) for lon,lat in ll]
lens=[0.]
for i in range(3):lens.append(lens[-1]+(nodes[i+1]-nodes[i]).length)
length=lens[-1]
def samplecenter(t):
    for i in range(3):
        if t<=lens[i+1]:
            r=(t-lens[i])/(lens[i+1]-lens[i])
            q=nodes[i].lerp(nodes[i+1],r)
            tang=(nodes[i+1]-nodes[i]).normalized()
            return q,Vector((-tang.y,tang.x,0))
    return nodes[-1],Vector((0,1,0))
def nearest_s(x,y):
    q=Vector((x,y,0));best=1e30;res=0.
    for i in range(3):
        d=nodes[i+1]-nodes[i];t=max(0,min(1,(q-nodes[i]).dot(d)/d.length_squared))
        p=nodes[i]+t*d;dd=(p-q).length_squared
        if dd<best:best=dd;res=lens[i]+t*(lens[i+1]-lens[i])
    return res
east=sample(nodes[0].x,nodes[0].y)
west=sample(nodes[-1].x,nodes[-1].y)
def grade(t):
    # conservative straight grade endpoint interpolation; pending survey
    return east+(west-east)*t/length
# Lift each PREVIOUS road-study mesh without editing original SRTM surface.
moved=0
for obj in list(col.objects):
    if obj.type!="MESH":continue
    for v in obj.data.vertices:
        x,y,z=v.co;s0=nearest_s(x,y);p,n=samplecenter(s0)
        dz=grade(s0)-sample(p.x,p.y)
        v.co.z+=dz
    obj.data.update();moved+=1
# Create geomorph between new road+walk edge and untouched radar DEM.
ground=bpy.data.materials.get("ES_Roadside_Earth_Study")
if ground is None:
    ground=bpy.data.materials.new("ES_Roadside_Earth_Study");ground.use_nodes=True
    p=ground.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=(.21,.245,.19,1);p.inputs["Roughness"].default_value=.95
    tx=ground.node_tree.nodes.new("ShaderNodeTexNoise");tx.inputs["Scale"].default_value=24
    ramp=ground.node_tree.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color=(.16,.19,.12,1);ramp.color_ramp.elements[1].color=(.30,.29,.20,1)
    ground.node_tree.links.new(tx.outputs["Fac"],ramp.inputs[0]);ground.node_tree.links.new(ramp.outputs["Color"],p.inputs["Base Color"])
def mesh(name,v,f,ma):
    m=bpy.data.meshes.new(name+"_mesh");m.from_pydata(v,[],f);m.update()
    o=bpy.data.objects.new(name,m);col.objects.link(o);m.materials.append(ma);return o
for side in (-1,1):
    vs=[];fs=[];N=92
    for i in range(N+1):
        t=length*i/N;q,n=samplecenter(t);z=grade(t)
        for off in (5.16,6.2,9.0,14.0,19.0):
            h=sample(q.x+n.x*off*side,q.y+n.y*off*side)
            w={5.16:0.,6.2:.08,9.0:.43,14.0:.87,19.0:1.}[off]
            y=(1-w)*(z+.16) + w*(h+.02)
            vs.append((q.x+n.x*off*side,q.y+n.y*off*side,y))
    for i in range(N):
        for j in range(4):
            k=i*5+j;fs.append((k,k+1,k+6,k+5))
    mesh("ES_V5_EmbankmentLeft" if side<0 else "ES_V5_EmbankmentRight",vs,fs,ground)
# Better native-scale hedges/trees, no city building invented without photographic evidence.
random.seed(20261021)
bark=bpy.data.materials.new("ES_V5_TreeBark_Procedural");bark.diffuse_color=(.22,.17,.14,1);bark.use_nodes=True
bark.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.18,.15,.115,1)
leafm=[]
for i,c in enumerate(((.12,.19,.11),(.18,.24,.12),(.22,.29,.14))):
    ma=bpy.data.materials.new("ES_V5_ParkFoliage_%d"%i);ma.diffuse_color=(*c,1);ma.use_nodes=True
    p=ma.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=(*c,1);p.inputs["Roughness"].default_value=.91
    leafm.append(ma)
# Trees only for CAMERA COMPOSITION study, not asserted real-world position.
for k,t in enumerate((8,19,29,41,50,61,73,81)):
    q,n=samplecenter(t)
    side=-1 if k%2 else 1
    off=10.0+random.uniform(-1.0,3.0)
    p=q+n*off*side;groundz=sample(p.x,p.y)
    height=random.uniform(5.2,8.8)
    # tapered trunk + secondary branches, smoothly-shaded faceted-natural wood
    bpy.ops.mesh.primitive_cone_add(vertices=12,radius1=.27,radius2=.11,depth=height*.75,location=(p.x,p.y,groundz+height*.375))
    tr=bpy.context.object;tr.name="ES_V5_ParkTrunk_%02d"%k
    for collection in list(tr.users_collection):collection.objects.unlink(tr)
    col.objects.link(tr);tr.data.materials.append(bark)
    for face in tr.data.polygons:face.use_smooth=True
    for j in range(5):
        ox=random.uniform(-1.0,1.0);oy=random.uniform(-1.0,1.0);oz=height*random.uniform(.64,.96)
        rad=random.uniform(1.5,2.45)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=1,location=(p.x+ox,p.y+oy,groundz+oz))
        ob=bpy.context.object;ob.name="ES_V5_ParkCanopy_%02d_%d"%(k,j)
        for collection in list(ob.users_collection):collection.objects.unlink(ob)
        col.objects.link(ob)
        ob.scale=(rad,rad*.80,rad*.72)
        ob.data.materials.append(leafm[(k+j)%3])
        for face in ob.data.polygons:face.use_smooth=True
# Restore camera on grade, recompute targeting
cam=bpy.data.objects["ES_CAM_EastRoad_FPSEye"]
a,_=samplecenter(4.)
b,_=samplecenter(50.)
cam.location=(a.x,a.y,grade(4.)+1.72)
target=Vector((b.x,b.y,grade(50.)+1.55))
cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
# Explicit metadata for quality gate
s["ES_V5_Grade"]="endpoint interpolation assumed, NOT measured; V4 SRTM depression not plausible road grade"
s["ES_V5_OriginalTerrainRetained"]=True
s["ES_V5_ParkTreeLocations"]="design study only, unverified OSM/site"
s["ES_V5_UnityOrAndroidTested"]=False
result={"regraded_road_meshes":moved,"new_organic_and_terrain_objects":len(col.objects)-moved-2,"site_width_verified":False,"demo_rig":"Blender 5.2, no Unity","road_end_dem_height_difference":round(west-east,2),"environment_model_finished":False}
