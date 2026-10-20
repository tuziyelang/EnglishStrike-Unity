"""Huanghelou (Yellow Crane Tower) architectural reference prototype.
Original geometry generated from published 1985 tower characteristics: 51.4 m,
five eaves levels, golden glazed roofs, red columns, 60 curling eave tips.
NOT a surveyed architectural reconstruction or Unity game-ready asset.
Blender 5.2; standalone bpy script, originally made for EnglishStrike.
"""
import bpy, math, random
from mathutils import Vector
random.seed(86)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.render.engine='BLENDER_EEVEE'
scene.render.resolution_x=1050
scene.render.resolution_y=790
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.world = bpy.data.worlds.new('WuhanOvercastBlueHour')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.065,.105,.155,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.45

def material(name,c,metal=0,rough=.48,em=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=(*c,1)
 bs.inputs['Metallic'].default_value=metal
 bs.inputs['Roughness'].default_value=rough
 if em:
  bs.inputs['Emission Color'].default_value=(*c,1)
  bs.inputs['Emission Strength'].default_value=em
 return m
roof=material('Roof_Gold_Glazed_Ceramic',(.76,.49,.105),.32,.29)
roof_light=material('Roof_Glaze_Reflective_Highlights',(.93,.70,.22),.22,.27)
ridge=material('Ridge_GoldAged',(.67,.43,.11),.43,.38)
vermilion=material('Wood_RedVermilion',(.40,.085,.055),.18,.35)
wood_dark=material('Roof_UnderEave_WarmBrown',(.17,.06,.045),.14,.50)
lattice=material('Window_LatticeDarkWood',(.21,.075,.047),.1,.45)
glass=material('Window_SmokedGlass',(.055,.12,.16),.46,.26)
painted=material('Bracket_TurquoiseTraditional',(.055,.38,.33),.17,.39)
cloud=material('Beam_PaintedBlueGreen',(.08,.24,.30),.22,.48)
stone=material('Podium_GraniteGray',(.47,.48,.45),.08,.76)
stone_dark=material('Stairs_GraniteWear',(.30,.31,.32),.08,.83)
metal=material('Brass_Bells_Burnished',(.67,.49,.20),.70,.33)
black=material('Signboard_BlackLacquer',(.06,.055,.045),.21,.37)
light=material('WarmWindowInterior',(.85,.54,.25),.08,.46,1.2)

def bevel(obj,width=.05,segments=2):
 if width>0:
  mod=obj.modifiers.new('Hand-finished edges','BEVEL');mod.width=width;mod.segments=segments
  mod2=obj.modifiers.new('Adjusted normals','WEIGHTED_NORMAL')
 return obj

def cube(name,pos,dimensions,mat,b=.015):
 bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
 ob=bpy.context.object;ob.name=name;ob.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 ob.data.materials.append(mat);bevel(ob,b)
 return ob

def cyl(name,loc,r,depth,mat,verts=12):
 bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=loc)
 o=bpy.context.object;o.name=name;o.data.materials.append(mat)
 bevel(o,min(.035,r*.1))
 return o

def linkrod(name,a,b,rad,mat,vertices=8):
 a,b=Vector(a),Vector(b);d=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=rad,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(mat)
 return o

def mesh(name,verts,faces,mat):
 me=bpy.data.meshes.new(name+'_geom');me.from_pydata(verts,[],faces);me.update()
 ob=bpy.data.objects.new(name,me);bpy.context.collection.objects.link(ob)
 ob.data.materials.append(mat);return ob

def octagon(h,ch=.25):
 # Square body with chamfered vertical corners, meters
 return [(-h,-h*(1-ch)),(-h*(1-ch),-h),(h*(1-ch),-h),(h,-h*(1-ch)),
         (h,h*(1-ch)),(h*(1-ch),h),(-h*(1-ch),h),(-h,h*(1-ch))]

def prism(name,width,zlow,zhigh,mat):
 p=octagon(width/2)
 v=[(x,y,zlow) for x,y in p]+[(x,y,zhigh) for x,y in p]
 f=[tuple(reversed(range(8))),tuple(range(8,16))]+[(i,(i+1)%8,(i+1)%8+8,i+8) for i in range(8)]
 return mesh(name,v,f,mat)

# 3-tier granite foundations; original tower stands on Snake Hill terrain;
# the hill elevation is unknown here and MUST be obtained independently.
cube('PODIUM_LowerGraniteTerrace',(0,0,.42),(45,45,.84),stone,.12)
cube('PODIUM_SecondGraniteTerrace',(0,0,1.13),(41.8,41.8,.59),stone,.065)
cube('PODIUM_UpperGraniteTerrace',(0,0,1.78),(38.6,38.6,.71),stone,.07)
# southern front stairs (-Y) onto platform
for i in range(12):
 h=.20+i*.14
 cube('STAIR_Front_%02d'%i,(0,-22.8+i*.46,h/2),(13,.48,h),stone_dark,.025)
# stone parapet balustrade at platform perimeter
for side in range(4):
 a=side*math.pi/2
 for i in range(18):
  offset=-17+i*2
  x,y=(offset,20) if side==0 else ((20,offset) if side==1 else ((offset,-20) if side==2 else (-20,offset)))
  # break southern railing for stairs
  if side==2 and abs(offset)<7:continue
  cyl('PODIUM_StoneBaluster_%d_%02d'%(side,i),(x,y,2.46),.13,.9,stone,8)
 # railing over posts
 if side==0:cube('PODIUM_RailNorth',(0,20,2.92),(36,.3,.23),stone,.04)
 if side==1:cube('PODIUM_RailEast',(20,0,2.92),(.3,36,.23),stone,.04)
 if side==3:cube('PODIUM_RailWest',(-20,0,2.92),(.3,36,.23),stone,.04)
 for seg in (-1,1):
  if side==2:cube('PODIUM_RailSouth_%d'%seg,(seg*12,-20,2.92),(10,.3,.23),stone,.04)

# Actual exterior has 5 roofs; red structural wooden-inspired pillars.
# Body spans approx 30 m on first level to 18 m on top level.
levels=[30,27,24,21,18]
base_z=2.25
floor_h=7.42
column_count=0
roof_corner_count=0
for ix,w in enumerate(levels):
 bottom=base_z+ix*floor_h
 eave=bottom+floor_h-.17
 half=w/2
 prism('BODY_Level%d_OctagonalMasonry'%(ix+1),w*.86,bottom+1.02,eave-.61,wood_dark)
 # lower polished red floor-course and turquoise window apron
 prism('BODY_Level%d_WoodSkirting'%(ix+1),w*.94,bottom+.05,bottom+.7,vermilion)
 prism('BODY_Level%d_TurquoiseFrieze'%(ix+1),w*.94,eave-1.05,eave-.57,painted)
 # 12 red columns per storey distributed around square; 60 visible tier columns
 pillar_positions=[]
 for side in range(4):
  for i in range(3):
   t=(i+1)/4
   if side==0:x,y=-half+2*t*half,-half*.94
   if side==1:x,y=half*.94,-half+2*t*half
   if side==2:x,y=-half+2*t*half,half*.94
   if side==3:x,y=-half*.94,-half+2*t*half
   pillar_positions.append((x,y))
 for j,(x,y) in enumerate(pillar_positions):
  cyl('COLUMN_Level%d_%02d'%(ix+1,j),(x,y,(bottom+eave)/2),.32,eave-bottom,vermilion,16)
  cyl('COLUMN_BaseLevel%d_%02d'%(ix+1,j),(x,y,bottom+.16),.39,.28,stone,16)
  cyl('COLUMN_CapLevel%d_%02d'%(ix+1,j),(x,y,eave-.25),.42,.44,painted,16)
  column_count+=1
 # 4 faces: smoked glass, warm backlit interior, dark lattice grids
 for s in range(4):
  face=half*.86+.06
  zlo=bottom+1.45;zhi=eave-1.25;cz=(zlo+zhi)/2
  if s in (0,2):
   y=(-face if s==0 else face)
   cube('WINDOW_Glass%d_%d'%(ix+1,s),(0,y,cz),(w*.68,.14,zhi-zlo),glass,.012)
   # window cadence: vertical mullions
   for k in range(11):
    x=-w*.34+k*w*.068
    cube('WINDOW_MullionV_L%d_S%d_%02d'%(ix+1,s,k),(x,y+(.09 if s==2 else -.09),cz),(.085,.16,zhi-zlo),lattice,.01)
   for k in range(5):
    z=zlo+(zhi-zlo)*k/4
    cube('WINDOW_MullionH_L%d_S%d_%02d'%(ix+1,s,k),(0,y+(.10 if s==2 else -.10),z),(w*.68,.17,.07),lattice,.01)
  else:
   x=face*(1 if s==1 else -1)
   cube('WINDOW_Glass%d_%d'%(ix+1,s),(x,0,cz),(.14,w*.68,zhi-zlo),glass,.012)
   for k in range(11):
    y=-w*.34+k*w*.068
    cube('WINDOW_MullionV_L%d_S%d_%02d'%(ix+1,s,k),(x+(.09 if s==1 else -.09),y,cz),(.16,.085,zhi-zlo),lattice,.01)
   for k in range(5):
    z=zlo+(zhi-zlo)*k/4
    cube('WINDOW_MullionH_L%d_S%d_%02d'%(ix+1,s,k),(x+(.1 if s==1 else -.1),0,z),(.17,w*.68,.07),lattice,.01)
 # Four-sided projecting gallery banisters between eaves
 for side in range(4):
  rail=w*.53; rheight=bottom+1.20
  for j in range(10):
   v=-rail+j*(2*rail/9)
   if side==0:x,y=v,-rail
   elif side==1:x,y=rail,v
   elif side==2:x,y=v,rail
   else:x,y=-rail,v
   cyl('GALLERY_Column%d_%d_%02d'%(ix+1,side,j),(x,y,rheight),.095,1.3,vermilion,8)
  if side in (0,2):cube('GALLERY_Railing%d_%d'%(ix+1,side),(0,-rail if side==0 else rail,rheight+.68),(2*rail,.22,.18),vermilion,.018)
  else:cube('GALLERY_Railing%d_%d'%(ix+1,side),(rail if side==1 else -rail,0,rheight+.68),(.22,2*rail,.18),vermilion,.018)
 # bracket sets under each edge, alternating turquoise and vermilion
 for j in range(20):
  theta=2*math.pi*j/20
  dx,dy=math.cos(theta),math.sin(theta)
  radius=(half+.30)/max(abs(dx),abs(dy))
  x,y=dx*radius,dy*radius
  ob=cube('DOUGONG_Bracket%d_%02d'%(ix+1,j),(x,y,eave-.43),(1.6,.46,.48),painted if j%2 else vermilion,.06)
  ob.rotation_euler[2]=theta
 # roof perimeter 12 uplifted tips around a square with 8 side-edge scallops.
 ehalf=half+2.7
 p=[(ehalf,ehalf),(ehalf*.25,ehalf),(-ehalf*.25,ehalf),(-ehalf,ehalf),
    (-ehalf,ehalf*.25),(-ehalf,-ehalf*.25),(-ehalf,-ehalf),
    (-ehalf*.25,-ehalf),(ehalf*.25,-ehalf),(ehalf,-ehalf),(ehalf,-ehalf*.25),(ehalf,ehalf*.25)]
 n=len(p)
 outer=[(x,y,eave+(1.05 if abs(x)==ehalf and abs(y)==ehalf else .23)) for x,y in p]
 mid=[(x*.78,y*.78,eave+1.64) for x,y in p]
 inner=[(x*.48,y*.48,eave+3.0) for x,y in p]
 tip_z=eave+(4.40 if ix<4 else 8.40)
 # eave eaves curve into central apex; main fifth roof reaches high spire.
 roofvs=outer+mid+inner+[(0,0,tip_z)]
 roofpoly=[]
 for j in range(n):
  j2=(j+1)%n
  roofpoly.append((j,j2,n+j2,n+j))
  roofpoly.append((n+j,n+j2,2*n+j2,2*n+j))
  roofpoly.append((2*n+j,2*n+j2,3*n))
 roof_obj=mesh('ROOF_Level%d_5LayerGlazedTiles'%(ix+1),roofvs,roofpoly,roof)
 # red timber soffit under the flying eave ring
 for j in range(n):
  x,y,z=outer[j];xx,yy,zz=outer[(j+1)%n]
  linkrod('EAVE_Level%d_Edge%d'%(ix+1,j),(x,y,z-.18),(xx,yy,zz-.18),.22,wood_dark,10)
  # each point is a turned eave tip (12 per level => 60)
  rv=Vector((x,y,0));rv.normalize()
  p0=(x,y,z);p1=(x+rv.x*.57,y+rv.y*.57,z+.63)
  linkrod('EAVE_TurnedUpTip_L%d_%02d'%(ix+1,j),p0,p1,.13,ridge,8)
  # tiny hanging metal bells on corner tips
  bx,by=x+rv.x*.26,y+rv.y*.26
  if j%3==0:
   linkrod('EAVE_BellCord_L%d_%02d'%(ix+1,j),(bx,by,z-.20),(bx,by,z-.64),.033,metal,6)
   cyl('EAVE_BellCup_L%d_%02d'%(ix+1,j),(bx,by,z-.72),.17,.23,metal,10)
  roof_corner_count+=1
 # tile bands follow ascending roof contours; true raised geometry, not pasted roof image
 for j in range(n):
  p0=Vector(outer[j]);p1=Vector(outer[(j+1)%n]);m0=Vector(mid[j]);m1=Vector(mid[(j+1)%n]);i0=Vector(inner[j]);i1=Vector(inner[(j+1)%n]);
  for k in range(1,6):
   t=k/6
   out=p0.lerp(p1,t);midd=m0.lerp(m1,t);ins=i0.lerp(i1,t)
   linkrod('ROOF_TileRibOuter_%d_%d_%d'%(ix,j,k),out+Vector((0,0,.04)),midd+Vector((0,0,.04)),.043,roof_light,6)
   linkrod('ROOF_TileRibInner_%d_%d_%d'%(ix,j,k),midd+Vector((0,0,.04)),ins+Vector((0,0,.04)),.041,roof_light,6)
 # ridge roof faces and top ridge decoration
 for j in range(n):
  x,y,z=inner[j]
  linkrod('RIDGE_Level%d_%d'%(ix+1,j),(x,y,z+.13),(0,0,tip_z),.12,ridge,8)
 # signboard/plaque front on each story; lettering not fabricated
 cube('PLAQUE_Level%d_BlankPendingVerifiedCalligraphy'%(ix+1),(0,-half-.19,eave-1.66),(4.7,.22,.9),black,.055)

# Extra porch columns atop podium to reflect published 72 red pillars aggregate
for i in range(12):
 t=2*math.pi*i/12
 px,py=17*math.cos(t),17*math.sin(t)
 cyl('PORTICO_ExtraPillar_%02d'%i,(px,py,2.48),.21,.72,vermilion,12)
 column_count+=1
# crowning finial at exact 51.4 m
cyl('TOP_BrassPagodaSpire',(0,0,50.05),.36,2.24,metal,20)
bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,radius=.5,location=(0,0,51.0))
bpy.context.object.name='TOP_BrassFinial';bpy.context.object.data.materials.append(metal)
# stylized sapphire-blue sky presentation, not part of game export
cube('ENV_StoneCourt',(0,0,-.25),(62,62,.4),stone_dark,.0)

def aim(obj,target):obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
for name,loc,power,size,color in [
 ('LIGHT_EastLowSun',(43,-40,72),30000,55,(1.0,.78,.51)),
 ('LIGHT_Skyfill',(-35,12,70),21000,45,(.58,.75,1.0)),
 ('LIGHT_Rim',(0,45,50),13000,32,(.9,.92,1.0))]:
 datab=bpy.data.lights.new(name,'AREA');datab.energy=power;datab.shape='DISK';datab.size=size;datab.color=color
 obj=bpy.data.objects.new(name,datab);bpy.context.collection.objects.link(obj);obj.location=loc;aim(obj,(0,0,26))
cam=bpy.data.cameras.new('CAM_SouthGate_Arrival_3Quarter');o=bpy.data.objects.new('CAM_SouthGate_Arrival_3Quarter',cam);bpy.context.collection.objects.link(o)
o.location=(65,-91,33);aim(o,(0,0,24));cam.type='ORTHO';cam.ortho_scale=82;scene.camera=o
cam2=bpy.data.cameras.new('CAM_WestArchitectural');oo=bpy.data.objects.new('CAM_WestArchitectural',cam2);bpy.context.collection.objects.link(oo)
oo.location=(-110,-18,33);aim(oo,(0,0,25));cam2.type='ORTHO';cam2.ortho_scale=78
scene.view_settings.view_transform='AgX'
scene['landmark_name']='黄鹤楼 Yellow Crane Tower (1985 reconstruction)'
scene['elevation_status']='terrain/DEM unknown; foundation y=0 is local, not surveyed sea level'
scene['source_geometry']='OSM way 81641900 location; architectural massing informed by public-source published dimensions'
scene['reference_metadata']='Height 51.4 m, 5 eaves, 72 columns, 60 curled tips — drawing interpretation, NOT a measured replica'
scene['production_status']='architectural silhouette/detail visual prototype, pending comparison to verified photo, UV textures and Unity import'
result={'mesh_objects':len([a for a in bpy.data.objects if a.type=='MESH']),
        'count_pillars':column_count,'curled_tips':roof_corner_count,
        'roof_levels':len(levels),'dimensions_m':{'height':51.4,'bottom_width':30,'top_width':18},
        'material_count':len(bpy.data.materials),'cameras':[o.name,oo.name]}