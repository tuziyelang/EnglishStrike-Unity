"""V3 silhouette corrective study: replaces the V2 simplistic cone/pancake roof meshes
with curved swept roofs, raised corner tips, side-facing gables and low-draw-call tile ribs.
Needs Huanghelou V2 Blender 3D Jutsu scene; educational architecture interpretation only.
Not an architectural survey or an accepted game asset.
"""
import bpy, math
from mathutils import Vector
sc=bpy.context.scene
assert 'ROOF_Level1_5LayerGlazedTiles' in bpy.data.objects
# Clear all previous flattened roof/eave components while leaving buildings/columns/podia.
delete_starts=('ROOF_Level','ROOF_TileRib','RIDGE_Level','EAVE_Level','EAVE_TurnedUpTip',
 'EAVE_V2_','ROOF_V2_','RIDGE_V2_','GABLE_V2_','EAVE_BellCord','EAVE_BellCup')
previous=[o for o in list(bpy.data.objects) if o.type=='MESH' and o.name.startswith(delete_starts)]
for o in previous:bpy.data.objects.remove(o,do_unlink=True)
roof=bpy.data.materials['Roof_Gold_Glazed_Ceramic']
light=bpy.data.materials['Roof_Glaze_Reflective_Highlights']
ridge=bpy.data.materials['Ridge_GoldAged']
red=bpy.data.materials['Wood_RedVermilion']
wood=bpy.data.materials['Roof_UnderEave_WarmBrown']
teal=bpy.data.materials['Bracket_TurquoiseTraditional']
gold=bpy.data.materials['Brass_Bells_Burnished']
# More plausible weathered golden glaze, not neon lemon pancake tiles.
for ma,c,rough in [(roof,(.63,.355,.073),.38),(light,(.82,.55,.16),.33),(ridge,(.56,.32,.08),.44)]:
 ma.diffuse_color=(*c,1);n=ma.node_tree.nodes.get('Principled BSDF')
 n.inputs['Base Color'].default_value=(*c,1);n.inputs['Roughness'].default_value=rough
def mesh(name,vs,faces,ma):
 me=bpy.data.meshes.new(name+'_Geometry');me.from_pydata(vs,[],faces);me.update()
 ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob);ob.data.materials.append(ma)
 return ob
def cylinder(name,a,b,radius,material,segments=8):
 a,b=Vector(a),Vector(b);d=b-a
 if d.length<.003:return None
 bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=radius,depth=d.length,location=(a+b)*.5)
 obj=bpy.context.object;obj.name=name;obj.rotation_euler=d.to_track_quat('Z','Y').to_euler();obj.data.materials.append(material)
 return obj
def block(name,loc,dim,material,bevel=.03):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name
 o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(material)
 if bevel:
  md=o.modifiers.new('SoftHandEdge','BEVEL');md.width=bevel;md.segments=2
 return o
def vertex_tube_batch(name,paths,rad,segments,material):
 verts=[];faces=[]
 for path in paths:
  if len(path)<2:continue
  for idx,p in enumerate(path):
   p=Vector(p);d=Vector(path[min(idx+1,len(path)-1)])-Vector(path[max(0,idx-1)])
   if d.length<.001:d=Vector((0,0,1))
   d.normalize();q=d.cross(Vector((0,0,1)))
   if q.length<.05:q=d.cross(Vector((0,1,0)))
   q.normalize();h=d.cross(q).normalized()
   for k in range(segments):
    t=2*math.pi*k/segments
    verts.append(tuple(p+rad*(q*math.cos(t)+h*math.sin(t))))
  root=len(verts)-len(path)*segments
  for j in range(len(path)-1):
   for k in range(segments):
    a=root+j*segments+k;b=root+j*segments+(k+1)%segments
    faces.append((a,b,b+segments,a+segments))
 if verts:return mesh(name,verts,faces,material)
def interpolate_ring(theta,outer_half,z_eave,ix,t):
 co=math.cos(theta);si=math.sin(theta)
 radius=outer_half/max(abs(co),abs(si))
 # Winged corners, not circular round eaves. Upturn has smooth 22.5-degree falloff.
 edge=math.atan2(abs(si),abs(co))
 corner_signal=max(0,1-abs(edge-math.pi/4)/(math.pi/4))
 corner_signal=corner_signal**7
 radius_factor=1-t*.78
 # Folded/hip roof contour: corners upcurved, roof surface strongly concave near outer fringe.
 z=z_eave+(0.21 if t<.02 else 0)+2.65*corner_signal*(1-t)**3
 z+= (4.13 if ix<4 else 7.25)*(1-(1-t)**1.83)
 z+=(0.08*math.cos(8*theta))*(1-t)*t
 return (co*radius*radius_factor,si*radius*radius_factor,z)
verts_old_count=len(previous)
out_roofs=[]
N=64
for ix,w in enumerate([30,27,24,21,18]):
 lvl=ix+1
 eave=2.25+(ix+1)*7.42-.17
 outer_half=w/2+2.65
 ts=[0,.17,.38,.61,.83,1.]
 arr=[[interpolate_ring(2*math.pi*k/N,outer_half,eave,ix,t) for k in range(N)] for t in ts]
 vs=[p for ring in arr for p in ring]
 faces=[]
 for ri in range(len(ts)-1):
  for k in range(N):
   kn=(k+1)%N
   faces.append((ri*N+k,ri*N+kn,(ri+1)*N+kn,(ri+1)*N+k))
 faces.append(tuple((len(ts)-1)*N+k for k in range(N)))
 r=mesh('ROOF_V3_CurvedCrossHip_RoofL%d'%lvl,vs,faces,roof)
 out_roofs.append(r.name)
 # fine genuine geometry: combine all 64 tile lines and 8 seam rings into 1 mesh per type/storey
 paths=[]
 for k in range(N):
  if k%2:continue
  paths.append([(x,y,z+.035) for x,y,z in [ring[k] for ring in arr]])
 vertex_tube_batch('TILES_V3_GlazedRibs_L%d'%lvl,paths,.052,5,light)
 seam=[]
 for ring in (arr[1],arr[2],arr[3],arr[4]):
  seam.append([(*ring[k][:2],ring[k][2]+.02) for k in range(N)]+[(*ring[0][:2],ring[0][2]+.02)])
 vertex_tube_batch('TILES_V3_RowSeams_L%d'%lvl,seam,.021,5,ridge)
 # bottom shadow fascia seals the thin shell (which otherwise looks like a paper disc).
 outside=[Vector(v) for v in arr[0]]
 wood_ring=[]
 for k in range(N):
  a=outside[k];b=outside[(k+1)%N]
  wood_ring.append((tuple(a-Vector((0,0,.16))),tuple(b-Vector((0,0,.16)))))
 vertex_tube_batch('EAVES_V3_Fascia_L%d'%lvl,list(wood_ring),.16,6,wood)
 # four true sweeping corner wings, smoothly lifting past square footprint at diagonals
 wings=[]
 for c in range(4):
  theta=math.pi/4+c*math.pi/2
  p=Vector(interpolate_ring(theta,outer_half,eave,ix,0))
  dr=Vector((math.cos(theta),math.sin(theta),0))
  wings.append([tuple(p-0.4*dr),tuple(p+.75*dr+Vector((0,0,.6))),tuple(p+2.1*dr+Vector((0,0,1.65)))])
 vertex_tube_batch('EAVES_V3_FlyingCornerRidges_L%d'%lvl,wings,.175,7,ridge)
 # octagonal decorative edge rhythm (budget single batch per tier)
 trims=[]
 for k in range(0,N,4):
  p=Vector(arr[0][k]);q=Vector(arr[1][k])
  trims.append((tuple(p-Vector((0,0,.28))),tuple(q-Vector((0,0,.19)))))
 vertex_tube_batch('EAVES_V3_EaveUnderbraces_L%d'%lvl,list(trims),.065,5,teal)
 # Front/back + two side elevated cross-gables. Real tower has interpenetrating roof structures.
 # Shape is reconstruction pending photo view matching, not surveyed exact historical architecture.
 if ix<4:
  for s in range(4):
   th=s*math.pi/2
   direction=Vector((math.sin(th),-math.cos(th),0))
   tangent=Vector((math.cos(th),math.sin(th),0))
   center=direction*(w*.43)
   wing=w*.29
   def Q(x,dd,z):return tuple(center+tangent*x+direction*dd+Vector((0,0,eave+z)))
   # Raised shoulder / ridge starts behind projecting face, turns upward at tips
   v=[Q(0,-1.0,3.15),Q(0,3.1,3.36),
      Q(-wing,-1.0,.54),Q(-wing*1.08,3.28,.75),
      Q(wing,-1.0,.54),Q(wing*1.08,3.28,.75)]
   faces=[(0,1,3,2),(0,4,5,1)]
   mesh('GABLE_V3_SweepingSideRoof_L%d_S%d'%(lvl,s),v,faces,roof)
   vertex_tube_batch('GABLE_V3_SlopingRidge_L%d_S%d'%(lvl,s),[[v[0],v[1]],[v[2],v[3]],[v[4],v[5]]],.10,6,ridge)
   # compact dark front inset under tall pointed face (no invented Chinese writing)
   gbase=center+direction*2.73
   block('GABLE_V3_FrontPlaque_L%d_S%d'%(lvl,s),gbase+Vector((0,0,eave+.64)),(.01,.01,.01),red,0) if False else None
 # Red under-eave painted cloud bracket cadence, separate from the existing 20 brackets
 # only decorative structure, no copies of photogrammetry.
sc['roof_design']='V3 curved hip-eave form inferred from CC0 reference photographs, not a measured reconstruction'
sc['roof_change']='V2 layered shallow plates replaced with photo-guided deep corner-upturn roofs'
sc['geom_quality']='silhouette under evaluation; must pass multiview real photo comparison and mobile LOD'
result={'removed_v2_roof_components':verts_old_count,'new_roofs':out_roofs,'mesh_count':len([o for o in bpy.data.objects if o.type=='MESH']),'roof_design_verified':False}
