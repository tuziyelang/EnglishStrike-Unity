import bpy, math, random
from mathutils import Vector
random.seed(20261020)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'
sc.render.resolution_x=1060;sc.render.resolution_y=680;sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new("Study_BlueHour") if sc.world is None else sc.world
sc.world.use_nodes=True
bg=sc.world.node_tree.nodes.get('Background');bg.inputs['Color'].default_value=(.048,.071,.12,1);bg.inputs['Strength'].default_value=.7
sc.view_settings.view_transform='AgX'
def mat(n,c,rough=.65,metal=0,light=0,detail=False):
 m=bpy.data.materials.new(n);m.use_nodes=True;m.diffuse_color=(*c,1)
 p=m.node_tree.nodes.get("Principled BSDF");p.inputs['Base Color'].default_value=(*c,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
 if light:p.inputs['Emission Color'].default_value=(*c,1);p.inputs['Emission Strength'].default_value=light
 if detail:
  t=m.node_tree.nodes.new("ShaderNodeTexNoise");t.inputs['Scale'].default_value=35 if 'Asphalt' in n else 16;t.inputs['Detail'].default_value=4
  r=m.node_tree.nodes.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(*(x*.7 for x in c),1);r.color_ramp.elements[1].color=(*(min(x*1.3,1) for x in c),1)
  m.node_tree.links.new(t.outputs['Fac'],r.inputs['Fac']);m.node_tree.links.new(r.outputs['Color'],p.inputs['Base Color'])
  b=m.node_tree.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=.16;b.inputs['Distance'].default_value=.025
  m.node_tree.links.new(t.outputs['Fac'],b.inputs['Height']);m.node_tree.links.new(b.outputs['Normal'],p.inputs['Normal'])
 return m
A=mat('PBR_Asphalt_Wet_Study',(.105,.118,.131),.49,detail=True)
S=mat('PBR_GranitePaving_Study',(.37,.395,.39),.72,detail=True)
K=mat('PBR_KerbGranite_Study',(.51,.525,.515),.65,detail=True)
D=mat('StoneExpansionJoint_Study',(.13,.14,.14),.8)
G=mat('ParkGround_Study',(.14,.165,.14),.86,detail=True)
M=mat('LampGraphite_Study',(.10,.115,.13),.34,.75)
L=mat('WarmLampGlass_Study',(1,.63,.29),.22,.05,4)
W=mat('RainWater_Study',(.10,.14,.20),.11,.11)
B=mat('DarkBark_Study',(.19,.13,.085),.94,detail=True)
F=[mat('LeafTree_'+str(i),c,.93,detail=True) for i,c in enumerate([(.065,.125,.075),(.10,.16,.09),(.10,.19,.11),(.13,.15,.08)])]
# Grounded source: EXACT four vertices of OSM highway=secondary way 105570787.
origin=(114.299446,30.545515)
coords=[(114.2998925,30.5454695),(114.2995223,30.5454749),(114.2991095,30.5455364),(114.2989991,30.5455614)]
P=[Vector(((x-origin[0])*96200,-(y-origin[1])*110540,0)) for x,y in coords]
total=[0]
for i in range(1,len(P)):total.append(total[-1]+(P[i]-P[i-1]).length)
def tangent(i):
 if i==0:q=P[1]-P[0]
 elif i==len(P)-1:q=P[-1]-P[-2]
 else:q=(P[i]-P[i-1]).normalized()+(P[i+1]-P[i]).normalized()
 return Vector((q.x,q.y,0)).normalized()
T=[tangent(i) for i in range(len(P))];N=[Vector((-t.y,t.x,0)) for t in T]
def face_mesh(n,vs,fs,ma):
 me=bpy.data.meshes.new(n+'_Mesh');me.from_pydata([tuple(x) for x in vs],[],fs);me.update()
 o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);o.data.materials.append(ma);return o
def ribbon(n,a,b,z,ma):
 verts=[]
 for i,p in enumerate(P):
  verts.extend([p+N[i]*a+Vector((0,0,z)),p+N[i]*b+Vector((0,0,z))])
 o=face_mesh(n,verts,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(P)-1)],ma)
 return o
def box(n,location,dim,ma,be=.012):
 bpy.ops.mesh.primitive_cube_add(size=1,location=location);o=bpy.context.object;o.name=n;o.dimensions=dim
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(ma)
 if be:md=o.modifiers.new('SoftEdges','BEVEL');md.width=be;md.segments=2
 return o
def rod(n,a,b,r,ma,v=10):
 a=Vector(a);b=Vector(b);d=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=v,radius=r,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.name=n;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(ma);return o
def at(s):
 s=max(0,min(total[-1],s))
 for i in range(len(P)-1):
  if total[i]<=s<=total[i+1]:
   f=(s-total[i])/(total[i+1]-total[i]);q=P[i].lerp(P[i+1],f);t=(P[i+1]-P[i]).normalized()
   return q,t,Vector((-t.y,t.x,0))
 return P[-1],T[-1],N[-1]
road=ribbon('ACTUAL_OSM_Centerline_105570787_WidthUnverified_7mStudy',-3.5,3.5,.01,A)
road['OSM_Way']='105570787';road['VisualStudy_WidthAssumptionMeters']=7.
for n,a,b in [('North',3.59,6.5),('South',-6.5,-3.59)]:
 ribbon('Sidewalk_'+n+'_NOT_SURVEYED',a,b,.12,S)
 ribbon('ParkStrip_'+n+'_NOT_SURVEYED',b if b>0 else a,b+2 if b>0 else a-2,.035,G)
ribbon('Kerb_North_Study',3.5,3.6,.09,K)
ribbon('Kerb_South_Study',-3.6,-3.5,.09,K)
for i in range(1,int(total[-1]/2)):
 q,t,n=at(i*2)
 for side,a,b in [('N',3.62,6.48),('S',-6.48,-3.62)]:
  rod('SlabJoint_'+side+'_'+str(i),q+n*a+Vector((0,0,.134)),q+n*b+Vector((0,0,.134)),.009,D,4)
# Drain covers, repeated but simple game geometry.
for s in [15,40,64,80]:
 q,t,n=at(s)
 for side in [-1,1]:
  pos=q+n*side*3.29+Vector((0,0,.055))
  drain=box('Drain_'+str(s)+'_'+str(side),pos,(.39,.42,.025),M,.011)
  drain.rotation_euler[2]=math.atan2(t.y,t.x)
  for j in range(5):
   origin_bar=pos+t*((j-2)*.06)+Vector((0,0,.014))
   rod('DrainSlats_'+str(s)+'_'+str(side)+'_'+str(j),origin_bar-n*.14,origin_bar+n*.14,.008,D,6)
# Rain film shallow patches. Weather is art direction, not actual.
for s in [12,27,44,57,78]:
 q,t,n=at(s);center=q+n*random.uniform(-1.6,1.6)+Vector((0,0,.024))
 verts=[center+Vector((math.cos(j*2*math.pi/12)*random.uniform(.7,1.4),math.sin(j*2*math.pi/12)*random.uniform(.3,.85),0)) for j in range(12)]
 face_mesh('WetReflectionPatch_Study_'+str(s),verts,[(0,j,j+1) for j in range(1,11)],W)
# Street lamps. Their location/height are placeholders.
for sign,offset in [(1,6.6),(-1,-6.6)]:
 for k,s in enumerate([12,39,67]):
  q,t,n=at(s);base=q+n*offset
  rod('CityLampPost_'+str(sign)+'_'+str(k),base+Vector((0,0,.25)),base+Vector((0,0,4.55)),.062,M,12)
  a=base+Vector((0,0,4.45));b=a-n*sign*.94+Vector((0,0,.20))
  rod('CityLampArm_'+str(sign)+'_'+str(k),a,b,.046,M,10)
  shade=box('WarmLamp_'+str(sign)+'_'+str(k),b-Vector((0,0,.10)),(.47,.32,.07),L,.021)
  light=bpy.data.lights.new('CityLampOmni','POINT');light.energy=280;light.color=(1,.64,.34);light.shadow_soft_size=.55
  lo=bpy.data.objects.new('CityLampOmni_'+str(sign)+'_'+str(k),light);bpy.context.collection.objects.link(lo);lo.location=b-Vector((0,0,.2))
# Organic street-tree proxies. Species and positions NOT surveyed.
for sign,offset in [(1,7.7),(-1,-7.7)]:
 for k,s in enumerate([20,50,76]):
  q,t,n=at(s);base=q+n*offset
  height=random.uniform(4.7,5.9)
  rod('ShadeTree_Trunk_'+str(sign)+'_'+str(k),base,base+Vector((0,0,height)),.14,B,11)
  for j in range(5):
   phi=2*math.pi*j/5+.3;start=base+Vector((0,0,height*(.60+j*.05)))
   end=start+Vector((math.cos(phi)*1.30,math.sin(phi)*1.24,.55))
   rod('ShadeTree_Branch_'+str(sign)+'_'+str(k)+'_'+str(j),start,end,.040,B,8)
  for j in range(11):
   theta=2.39996*j
   pp=base+Vector((math.cos(theta)*random.uniform(.6,1.3),math.sin(theta)*random.uniform(.7,1.4),height*(.69+random.uniform(-.1,.23))))
   bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=pp)
   o=bpy.context.object;o.name='ShadeTree_LeafClump_'+str(sign)+'_'+str(k)+'_'+str(j)
   o.scale=(.75,.80,.60);o.data.materials.append(F[j%4])
# Blue-hour light, not a surveyed date/weather.
box('STUDY_GroundBeyondRoad',(0,0,-.24),(130,53,.38),G,0)
sun=bpy.data.lights.new('DuskDirectionalLight','SUN');sun.energy=2.2;sun.color=(1,.79,.63);sun.angle=math.radians(9)
light=bpy.data.objects.new('DuskDirectionalLight',sun);bpy.context.collection.objects.link(light);light.rotation_euler=(math.radians(50),math.radians(-22),math.radians(-24))
# FPS camera 1.68m at road east end
q,t,n=at(9);cam=bpy.data.cameras.new('CAM_FPSEye');cam.lens=28;cam.clip_end=160
ob=bpy.data.objects.new('CAM_FPSEye',cam);bpy.context.collection.objects.link(ob);ob.location=q-n*1.0+Vector((0,0,1.68))
look=q+t*37+Vector((0,0,1.7));ob.rotation_euler=(look-ob.location).to_track_quat('-Z','Y').to_euler();sc.camera=ob
cam2=bpy.data.cameras.new('CAM_GIS_Overview');cam2.type='ORTHO';cam2.ortho_scale=116
o=bpy.data.objects.new('CAM_GIS_Overview',cam2);bpy.context.collection.objects.link(o);o.location=(2,-52,74);o.rotation_euler=(Vector((0,0,0))-o.location).to_track_quat('-Z','Y').to_euler()
sc['source_centerline']='OSM way 105570787, 4 coordinates, ODbL 1.0 attribution required'
sc['authentic_extent_m']=round(total[-1],3)
sc['geography_rule']='Only centerline path is geographically grounded. Park walls/trees/lamp posts are design hypotheses, none map surveyed'
sc['physical_width_m']='UNKNOWN; 7m is visualisation assumption'
sc['texture_transfer']='Blender procedural shaders not necessarily exported as editable Unity PBR; needs baked texture workflow'
result={'road_length_m':round(total[-1],2),'meshCount':len([x for x in bpy.data.objects if x.type=='MESH']),'materials':len(bpy.data.materials),'camera':sc.camera.name,'landmark_reproduced':False}
