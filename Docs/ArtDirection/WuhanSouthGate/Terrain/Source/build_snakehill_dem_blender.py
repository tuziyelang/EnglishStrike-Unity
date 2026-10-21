"""SRTM/Mapzen measured Wuhan Snake Hill broad relief, 17 x 19 native-like grid.
Geography: X east, Y south, Z height relative to EGM96-ish 40.0m; NOT surveyed fine relief.
Standalone Blender scene creation; original height centimetres embedded as NUMERIC GIS values.
"""
import bpy, math
from mathutils import Vector
HEIGHT_CM = [[4023,4249,4192,4135,3784,3290,3198,3337,3577,3652,3768,4184,4224,4371,4381,4398,4340],[3958,4014,4100,4043,3608,3053,3197,3429,3636,3757,3854,3968,3964,3995,4107,4309,4556],[3928,4106,4145,4036,3650,3332,3344,3446,3612,3720,3673,3728,3730,3685,3728,3859,4214],[3960,4203,4252,3950,3634,3604,3599,3532,3556,3600,3546,3500,3546,3454,3436,3491,4097],[4122,4283,4102,3809,3680,3780,3876,3720,3734,3760,3728,3540,3487,3397,3392,3628,4088],[4329,4307,4041,3971,4064,4128,4099,4010,4111,4144,3951,3600,3569,3621,3722,4051,4276],[4456,4466,4384,4493,4686,4584,4327,4241,4412,4348,3984,3657,3880,4080,4137,4379,4380],[4582,4823,4923,4995,5110,5051,4860,4758,4843,4622,4213,4405,4600,4712,4748,4866,4689],[4628,4895,5110,5252,5272,5375,5725,5915,5854,5702,5293,5520,5652,5714,5742,5629,5491],[4154,4448,4874,5037,4980,5295,6108,6306,6412,6356,5983,6041,6344,6657,6886,6641,6594],[3828,4016,4456,4557,4592,4931,5301,5523,5807,6190,6045,6101,6249,6668,7272,7257,7336],[3992,3917,3934,4143,4310,4557,4623,4578,5009,5390,5502,5812,5892,5959,6585,6904,7120],[4560,4149,3793,3782,4136,4501,4592,4432,4668,4856,5128,5376,5385,5163,5666,6046,6263],[4956,4299,3816,3709,3794,4148,4378,4491,4593,4844,4915,4812,4714,4534,4999,5299,5282],[5010,4401,3987,3791,3780,3954,4298,4446,4737,5049,5021,4939,4548,4106,4257,4510,4494],[4740,4370,3967,3895,3970,4342,4430,4482,4632,4903,4931,5014,4458,3988,3965,3986,4068],[4243,4061,3836,3972,4114,4347,4394,4272,4439,4583,4564,4620,4522,4245,4111,4188,3951],[4008,3959,3797,3912,3940,3968,4020,3968,4396,4471,4286,4170,4541,4537,4326,4055,3639],[4205,4163,3941,3800,3800,3800,3800,3842,4091,4058,3960,3897,4112,4142,4026,3691,3212]]
WEST, EAST, SOUTH, NORTH = 114.2949,114.3003,30.5443,30.5497
ORIG_LON,ORIG_LAT=114.2976,30.5470
SRC_NX,SRC_NY=17,19
REFERENCE_ELEV_M=40.0
assert len(HEIGHT_CM)==SRC_NY and all(len(row)==SRC_NX for row in HEIGHT_CM)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
sc=bpy.context.scene
sc.render.engine='BLENDER_EEVEE'
sc.render.resolution_x=1080;sc.render.resolution_y=760;sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX'
sc.world=bpy.data.worlds.new('SnakeHill_Daylight') if not sc.world else sc.world
sc.world.use_nodes=True;bg=sc.world.node_tree.nodes.get('Background')
bg.inputs['Color'].default_value=(.25,.33,.46,1);bg.inputs['Strength'].default_value=.88
def XY(lon,lat):return ((lon-ORIG_LON)*96200,-(lat-ORIG_LAT)*110540)
def sample_cm(lon,lat):
 u=(lon-WEST)/(EAST-WEST)*(SRC_NX-1);v=(NORTH-lat)/(NORTH-SOUTH)*(SRC_NY-1)
 i=min(SRC_NX-2,max(0,int(u)));j=min(SRC_NY-2,max(0,int(v)))
 dx=max(0,min(1,u-i));dy=max(0,min(1,v-j))
 return HEIGHT_CM[j][i]*(1-dx)*(1-dy)+HEIGHT_CM[j][i+1]*dx*(1-dy)+HEIGHT_CM[j+1][i]*(1-dx)*dy+HEIGHT_CM[j+1][i+1]*dx*dy
def toxyz(lon,lat,zoff=0):
 x,y=XY(lon,lat)
 return (x,y,sample_cm(lon,lat)/100-REFERENCE_ELEV_M+zoff)
verts=[];cols=[]
for j in range(SRC_NY):
 lat=NORTH-j*(NORTH-SOUTH)/(SRC_NY-1)
 for i in range(SRC_NX):
  lon=WEST+i*(EAST-WEST)/(SRC_NX-1)
  v=toxyz(lon,lat);verts.append(v)
  h=HEIGHT_CM[j][i]/100
  # Vegetation height bands are illustrative color; not landuse survey.
  t=max(0,min(1,(h-29)/45))
  if t<.4: color=(.17+.05*t,.26+.15*t,.15+.02*t,1)
  else:color=(.22+.08*t,.31+.07*t,.17+.04*t,1)
  cols.append(color)
faces=[]
for j in range(SRC_NY-1):
 for i in range(SRC_NX-1):
  a=j*SRC_NX+i;faces.append((a,a+1,a+1+SRC_NX,a+SRC_NX))
mesh=bpy.data.meshes.new('SRTM_SnakeHill_30mNativeLikeGrid');mesh.from_pydata(verts,[],faces);mesh.update()
o=bpy.data.objects.new('SRTM_SnakeHill_Grounded_518x597m',mesh);bpy.context.collection.objects.link(o)
colors=mesh.color_attributes.new(name='DEMHeightTint',type='FLOAT_COLOR',domain='CORNER')
for face in mesh.polygons:
 for idx in face.loop_indices:
  colors.data[idx].color=cols[mesh.loops[idx].vertex_index]
m=bpy.data.materials.new('Study_HeightShading_NotLanduse');m.use_nodes=True
attrib=m.node_tree.nodes.new('ShaderNodeAttribute');attrib.attribute_name='DEMHeightTint'
pr=m.node_tree.nodes.get('Principled BSDF');pr.inputs['Roughness'].default_value=.92
m.node_tree.links.new(attrib.outputs['Color'],pr.inputs['Base Color']);o.data.materials.append(m)
def simple_mat(name,col,em=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1)
 if em:p.inputs['Emission Color'].default_value=(*col,1);p.inputs['Emission Strength'].default_value=em
 return m
gold=simple_mat('Marker_Gold',(1,.57,.12),.8)
cyan=simple_mat('ActualOSM_RoadCenterline',(0,.75,.85),1)
white=simple_mat('InformationLabels_Only',(.9,.9,.84))
red=simple_mat('TowerPosition_ActualOSM',(0.95,.18,.1),1)
def rod(name,aa,bb,radius,mat,segments=10):
 a,b=Vector(aa),Vector(bb);d=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=segments,location=(a+b)*.5,depth=d.length,radius=radius)
 ob=bpy.context.object;ob.name=name;ob.rotation_euler=d.to_track_quat('Z','Y').to_euler();ob.data.materials.append(mat);return ob
landmarks=[('Tower',114.297043,30.547084,red),('South_Gate',114.299098,30.545719,gold)]
for name,lon,lat,ma in landmarks:
 start=toxyz(lon,lat,.3);end=toxyz(lon,lat,29)
 rod('REFERENCE_MARKER_'+name,start,end,1.25,ma,16)
 # Sphere reference beacon
 bpy.ops.mesh.primitive_uv_sphere_add(segments=14,ring_count=8,radius=3.5,location=end)
 bpy.context.object.name='REFERENCE_BEACON_'+name;bpy.context.object.data.materials.append(ma)
 def make_text(t,zshift):
  cv=bpy.data.curves.new(t,'FONT');cv.body=t;cv.size=9;cv.extrude=.04
  ob=bpy.data.objects.new('LABEL_'+t,cv);bpy.context.collection.objects.link(ob);ob.location=Vector(end)+Vector((4,-3,zshift))
  ob.data.materials.append(white)
 make_text(name,3)
road=[(114.2998925,30.5454695),(114.2995223,30.5454749),(114.2991095,30.5455364),(114.2989991,30.5455614)]
for i in range(len(road)-1):
 x=toxyz(*road[i],.7);y=toxyz(*road[i+1],.7)
 rod('ACTUAL_OSM_EastRoad105570787_Segment_'+str(i),x,y,1.0,cyan,10)
# terrain alone doesn't invent skyline buildings, road width or exact steps.
sun=bpy.data.lights.new('LargeDaylight','SUN');sun.energy=2.2;sun.angle=math.radians(5)
lo=bpy.data.objects.new('LargeDaylight',sun);bpy.context.collection.objects.link(lo);lo.rotation_euler=(math.radians(45),0,math.radians(30))
cam=bpy.data.cameras.new('CAM_SnakeHill_AerialOblique');cam.type='ORTHO';cam.ortho_scale=850
obj=bpy.data.objects.new('CAM_SnakeHill_AerialOblique',cam);bpy.context.collection.objects.link(obj);obj.location=Vector((385,560,430))
obj.rotation_euler=(Vector((0,0,15))-obj.location).to_track_quat('-Z','Y').to_euler();sc.camera=obj
sc['source_terrain']='Mapzen AWS N30E114 SRTM 30m public elevation data; see Docs/ArtDirection/WuhanSouthGate/Terrain'
sc['license']='SRTM data courtesy USGS / Mapzen Terrain Tiles; road source © OpenStreetMap contributors ODbL'
sc['terrain_source_resolution']='~30m, 17x19 native-like grid, bilinear to 65x73 archive; not site surveyed'
sc['absolute_reference_m']=REFERENCE_ELEV_M
sc['elevation_is_not_exact_site_survey']=True
result={'terrain_vertices':len(mesh.vertices),'terrain_quads':len(mesh.polygons),'tower_elev_m':round(sample_cm(114.297043,30.547084)/100,2),'gate_elev_m':round(sample_cm(114.299098,30.545719)/100,2),'data_points':SRC_NX*SRC_NY,'actual_dem':True}
