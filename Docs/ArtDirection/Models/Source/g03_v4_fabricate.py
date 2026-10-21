"""English Strike G-03 design-derived mecha, Blender 5.2 3D Jutsu.
Revision v4: replaces previous cube-like robot prototype with true polygonal, beveled,
articulated hard-surface geometry. Original concept reference: G03_robot_front/back_reference.png.
3D geometry is procedural reconstruction, NOT an AI converted scan nor final certified game asset.
"""
import bpy, math, random
from mathutils import Vector
random.seed(306)

bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
for mat in list(bpy.data.materials):
    if mat.users == 0:
        bpy.data.materials.remove(mat)
scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 900
scene.render.resolution_y = 1020
scene.render.resolution_percentage = 100
scene.render.film_transparent = False
scene.render.image_settings.file_format = 'PNG'
scene.view_settings.view_transform = 'AgX'
scene.view_settings.look = 'AgX - High Contrast'
if not scene.world:
    scene.world = bpy.data.worlds.new('G03_World_Navy')
scene.world.use_nodes = True
scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(0.012,0.020,0.037,1)
scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=0.9

# This is an original mesh, not an image or borrowed game model.
def mat(name, color, metallic, roughness, emissive=0.0):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=tuple(color)+(1,)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=tuple(color)+(1,)
    p.inputs['Metallic'].default_value=metallic
    p.inputs['Roughness'].default_value=roughness
    if emissive:
        p.inputs['Emission Color'].default_value=tuple(color)+(1,)
        p.inputs['Emission Strength'].default_value=emissive
    return m
CERAMIC=mat('01_G03_SoftIvoryPaint',(0.78,0.80,0.77),.38,.29)
WHITE=mat('02_G03_HighlightPorcelain',(0.89,0.91,0.89),.27,.28)
CREAM=mat('03_G03_SideWornCeramic',(0.59,0.63,0.63),.58,.34)
DARK=mat('04_G03_CarbonJoint',(0.027,0.033,0.039),.72,.38)
METAL=mat('05_G03_MachinedSteel',(0.16,0.20,0.22),.88,.24)
GUN=mat('06_G03_Gunmetal',(0.075,0.092,0.100),.80,.34)
ORANGE=mat('07_G03_ServiceOrange',(0.87,0.25,0.024),.42,.27)
GOLD=mat('08_G03_ActuatorBrass',(0.74,0.40,0.09),.73,.25)
RED=mat('09_G03_CoreEmission',(1.0,0.017,0.008),.2,.20,5.6)
RED_GLOW=mat('10_G03_EyeEmission',(1.0,0.032,0.008),.13,.20,8)
GLASS=mat('11_G03_RedSatinGlass',(0.24,0.006,0.010),.5,.12,1.1)
DIRT=mat('12_G03_DarkPanelWells',(0.042,0.049,0.055),.4,.72)

root=bpy.data.objects.new('G03_HERO_EXPORT_ROOT',None)
bpy.context.collection.objects.link(root)
root['asset']='G-03 Ground Combat Robot'
root['quality']='design-derived pre-rig hard-surface mesh prototype; Unity/Android not tested'
root['front']='Blender -Y'
root['height_target_m']=3.12

# Every named mesh remains separate/editable. All semantic geometry is under root.
hero_objects=[]
def assign(obj,ma, bevel=.0):
    obj.data.materials.append(ma)
    obj.parent=root
    hero_objects.append(obj)
    if bevel>0:
        b=obj.modifiers.new('ChamferCNC','BEVEL');b.width=bevel;b.segments=2
        try:
            w=obj.modifiers.new('WeightedSurfaceNormals','WEIGHTED_NORMAL');w.keep_sharp=True
        except Exception:pass
    return obj

def cuboid(name,xyz,size,ma,b=.006):
    bpy.ops.mesh.primitive_cube_add(size=1,location=xyz)
    obj=bpy.context.object;obj.name=name;obj.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return assign(obj,ma,b)

def plate(name,points,front,thick,ma,bevel=.005):
    # points = convex contour in X-Z space, counterclockwise to point at camera -Y
    count=len(points)
    vertices=[(x,front,z) for (x,z) in points] + [(x,front+thick,z) for (x,z) in points]
    faces=[tuple(range(count)), tuple(range(2*count-1,count-1,-1))]
    for i in range(count):
        j=(i+1)%count
        faces.append((i,j,j+count,i+count))
    mesh=bpy.data.meshes.new(name+'_RealMesh')
    mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    return assign(obj,ma,bevel)

def loft(name, rings, ma, b=.008, sides=8):
    # Each ring (z,x_centre,y_centre,width,depth). Armored unibody with continuously
    # changing cross section, not stacked cubes.
    vertices=[];faces=[]
    for z,xc,yc,width,depth in rings:
        for i in range(sides):
            a=2*math.pi*i/sides + math.pi/8
            vertices.append((xc+width/2*math.cos(a),yc+depth/2*math.sin(a),z))
    for k in range(len(rings)-1):
        for i in range(sides):
            a=k*sides+i; nxt=k*sides+(i+1)%sides
            faces.append((a,nxt,nxt+sides,a+sides))
    faces += [tuple(range(sides-1,-1,-1)), tuple((len(rings)-1)*sides+i for i in range(sides))]
    mesh=bpy.data.meshes.new(name+'_LoftMesh');mesh.from_pydata(vertices,[],faces);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    return assign(obj,ma,b)

def cylinder(name,location,radius,depth,ma,axis='X',segments=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=radius,depth=depth,location=location)
    obj=bpy.context.object;obj.name=name
    if axis=='X':obj.rotation_euler=(0,math.pi/2,0)
    elif axis=='Y':obj.rotation_euler=(math.pi/2,0,0)
    return assign(obj,ma,.004)

def ring(name,xyz,r,thick,ma):
    bpy.ops.mesh.primitive_torus_add(major_segments=32,minor_segments=8,location=xyz,
                                     rotation=(math.pi/2,0,0),major_radius=r,minor_radius=thick)
    obj=bpy.context.object;obj.name=name
    return assign(obj,ma,0)

def beam(name,p1,p2,r,ma,sides=12):
    p1,p2=Vector(p1),Vector(p2)
    direction=p2-p1
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides,radius=r,depth=direction.length,location=(p1+p2)/2)
    obj=bpy.context.object;obj.name=name
    obj.rotation_euler=direction.to_track_quat('Z','Y').to_euler()
    return assign(obj,ma,.002)

def bolt(name,p,ma=METAL,r=.012):
    return cylinder(name,p,r,.012,ma,'Y',12)

def angled_fin(name,p1,p2,depth,ma):
    # solid capsule-like prop along a diagonal
    o=beam(name,p1,p2,depth,ma,8)
    return o

# --- Inner robotic chassis and spinal linkage: visible between outer plates ---
loft('CHASSIS_Trunk_EngineCore',[(1.78,0,.05,.43,.31),(1.93,0,.035,.50,.33),(2.15,0,0,.57,.43),(2.44,0,.01,.78,.50),(2.62,0,.06,.57,.31)],DARK,.023)
loft('CHASSIS_CervicalCore',[(2.53,0,.0,.25,.24),(2.78,0,.03,.17,.19),(2.89,0,.03,.19,.18)],METAL,.01)
loft('CHASSIS_PelvisFrame',[(1.56,0,.05,.62,.33),(1.66,0,.02,.77,.45),(1.82,0,.04,.75,.45),(1.92,0,.04,.42,.37)],GUN,.012)
for side in (-1,1):
    s='L' if side<0 else 'R'
    # shoulder mechanical ball housings with functional-looking concentric rings
    cx=side*.625
    cylinder('JOINT_'+s+'_ShoulderHub',(cx,-.015,2.49),.175,.26,METAL,'X')
    cylinder('JOINT_'+s+'_ShoulderInner',(cx+side*.16,-.015,2.49),.123,.047,DARK,'X')
    cylinder('JOINT_'+s+'_ShoulderOrange',(cx+side*.19,-.015,2.49),.071,.012,ORANGE,'X')
    cylinder('JOINT_'+s+'_HipPivot',(side*.399,.02,1.73),.195,.18,GUN,'X')
    cylinder('JOINT_'+s+'_HipDrive',(side*.488,.02,1.73),.127,.025,GOLD,'X')
    for z,rad in [(1.18,.137),(.31,.115)]:
        cylinder('JOINT_'+s+'_KneeAnkle_'+str(z),(side*.405,-.01,z),rad,.22,DARK,'X')
        cylinder('JOINT_'+s+'_JointTrim_'+str(z),(side*.51,-.01,z),rad*.56,.018,ORANGE,'X')
    cylinder('JOINT_'+s+'_Elbow',(side*.895,-.018,1.84),.12,.185,DARK,'X')
    cylinder('JOINT_'+s+'_ElbowBearing',(side*.999,-.018,1.84),.064,.019,GOLD,'X')

# --- Torso white armored chest, angular taper and recessed red core ---
loft('TORSO_InnerTorax',[(2.07,0,0,.47,.29),(2.25,0,-.01,.71,.42),(2.52,0,.02,.82,.42),(2.66,0,.07,.61,.33)],METAL,.014)
loft('TORSO_RibsWaist',[(1.83,0,0,.39,.25),(1.99,0,-.03,.43,.33),(2.11,0,-.03,.52,.34)],GUN,.012)
plate('TORSO_ChestPlate_Left',[(-.415,2.27),(-.52,2.46),(-.305,2.65),(-.096,2.61),(-.123,2.44),(-.20,2.32)],-.27,.11,CERAMIC,.016)
plate('TORSO_ChestPlate_Right',[(.20,2.32),(.123,2.44),(.096,2.61),(.305,2.65),(.52,2.46),(.415,2.27)],-.27,.11,CERAMIC,.016)
for side in (-1,1):
    s='L' if side<0 else 'R'
    plate('TORSO_Clavicle_'+s,[(side*.12,2.62),(side*.28,2.70),(side*.43,2.62),(side*.34,2.53)],-.295,.075,WHITE,.008)
    plate('TORSO_PectoralInsert_'+s,[(side*.18,2.42),(side*.31,2.43),(side*.35,2.48),(side*.25,2.51)],-.387,.017,DARK,.005)
    plate('TORSO_RedSlash_'+s,[(side*.28,2.46),(side*.39,2.465),(side*.44,2.49),(side*.35,2.505)],-.410,.011,RED,.003)
    plate('TORSO_RibArmor_'+s,[(side*.13,2.15),(side*.31,2.19),(side*.32,2.31),(side*.14,2.31)],-.246,.076,CERAMIC,.013)
    for i in range(4):
        beam('TORSO_RibWire_'+s+str(i),(side*(.22+i*.018),-.28,2.06),(side*(.27+i*.016),-.30,2.14),.010,METAL,8)

# Big recessed six-sided red weak-point. Front faces -Y.
plate('CORE_HexagonalGasket',[(-.13,2.365),(.0,2.43),(.13,2.365),(.13,2.215),(.0,2.15),(-.13,2.215)],-.384,.033,DARK,.009)
plate('CORE_MachinedRedBezel',[(-.112,2.36),(0,2.42),(.112,2.36),(.112,2.225),(0,2.165),(-.112,2.225)],-.425,.025,ORANGE,.009)
plate('CORE_G03_RedWeakPoint',[(-.089,2.345),(0,2.390),(.089,2.345),(.089,2.242),(0,2.195),(-.089,2.242)],-.455,.022,RED_GLOW,.008)
ring('CORE_LuminousRing',(0,-.470,2.295),.078,.008,RED)
# focal center, visible under combat lights
cylinder('CORE_InnerEmitter',(0,-.491,2.296),.038,.012,WHITE,'Y')
for x in (-.095,.095):
    bolt('CORE_BezelFastener_'+str(x),(x,-.471,2.290),METAL,.011)

# Abdomen hydraulic linkage, narrow waist and hanging segmented abdominal shield
for i in range(5):
    z=2.085+i*.038
    plate('ABDOMEN_BellyLink_'+str(i),[(-.125,z),(.125,z),(.135,z+.024),(-.135,z+.024)],-.260,.05,DIRT,.005)
for side in (-1,1):
    s='L' if side<0 else 'R'
    beam('ABDOMEN_SpinePiston_'+s,(side*.16,.035,1.82),(side*.27,.02,2.24),.032,METAL)
    beam('ABDOMEN_SpineChrome_'+s,(side*.16,-.025,1.83),(side*.25,-.045,2.22),.014,GOLD)

# Pelvis front guard white armor, split skirt fins and posterior frame
plate('HIP_CentralCuirass',[(-.235,1.77),(-.13,1.89),(.13,1.89),(.235,1.77),(.15,1.54),(-.15,1.54)],-.293,.09,CERAMIC,.016)
plate('HIP_BellyPlate',[(-.113,1.83),(.113,1.83),(.145,1.75),(0,1.66),(-.145,1.75)],-.394,.028,WHITE,.009)
for side in (-1,1):
    s='L' if side<0 else 'R'
    plate('HIP_HangingSkirt_'+s,[(side*.30,1.88),(side*.46,1.84),(side*.49,1.53),(side*.40,1.50),(side*.26,1.65)],-.155,.16,CERAMIC,.012)
    bolt('HIP_OpticBolt_'+s,(side*.37,-.254,1.78),ORANGE,.017)

# Head and face: dark inset visor, white cheek armor, red two-eye cluster, antenna.
loft('HEAD_SensorNeck',[(2.67,0,.005,.175,.20),(2.80,0,.01,.195,.21)],GUN,.009)
loft('HEAD_CraniumHardShell',[(2.75,0,-.006,.25,.26),(2.87,0,-.01,.39,.34),(3.005,0,.01,.32,.29),(3.095,0,.05,.24,.20)],CERAMIC,.016)
plate('HEAD_MaskDarkVisor',[(-.14,2.847),(-.155,2.962),(-.075,3.002),(.075,3.002),(.155,2.962),(.14,2.847)],-.206,.036,DARK,.009)
plate('HEAD_VisorChevron',[(-.138,2.965),(-.09,3.011),(.09,3.011),(.138,2.965),(.075,2.976),(-.075,2.976)],-.245,.012,ORANGE,.003)
for side in (-1,1):
    s='L' if side<0 else 'R'
    plate('HEAD_Cheek_'+s,[(side*.129,2.775),(side*.198,2.838),(side*.191,2.954),(side*.130,2.960),(side*.085,2.857)],-.159,.090,WHITE,.011)
    cylinder('HEAD_EarDrive_'+s,(side*.218,.016,2.900),.085,.046,GUN,'X')
    cylinder('HEAD_EarGlow_'+s,(side*.246,.016,2.900),.047,.015,ORANGE,'X')
    cylinder('HEAD_RedOpticalEye_'+s,(side*.064,-.260,2.944),.037,.013,RED_GLOW,'Y',16)
    cuboid('HEAD_RedEyeShutter_'+s,(side*.064,-.280,2.908),(.079,.015,.008),RED,.003)
    beam('HEAD_WhipAntenna_'+s,(side*.130,.087,3.080),(side*.134,.103,3.235),.009,GUN,10)
    cylinder('HEAD_AntennaEmitter_'+s,(side*.134,.103,3.242),.017,.028,RED,'Z',12)
plate('HEAD_ChinBaffle',[(-.077,2.80),(.077,2.80),(.105,2.858),(-.105,2.858)],-.242,.042,METAL,.009)
for i in range(4):
    cuboid('HEAD_FaceGrille_'+str(i),(-.055+i*.036,-.265,2.814),(.015,.012,.045),DARK,.002)

# Main large pauldrons; asymmetrical side weapon mount, faceted continuous silhouettes.
for side in (-1,1):
    s='L' if side<0 else 'R'
    xc=side*.790
    loft('SHOULDER_'+s+'_MachinedArmor',[(2.20,xc,.035,.470,.390),(2.36,xc,.02,.598,.478),(2.52,xc,.05,.650,.50),(2.68,xc,.105,.570,.395),(2.745,xc,.12,.455,.270)],CERAMIC,.020)
    loft('SHOULDER_'+s+'_TopCrown',[(2.633,xc,.005,.55,.367),(2.704,xc,.04,.51,.36),(2.735,xc,.07,.42,.29)],WHITE,.012)
    plate('SHOULDER_'+s+'_FrontImpactShield',[(side*.49,2.48),(side*.57,2.67),(side*.935,2.71),(side*1.098,2.555),(side*1.04,2.323),(side*.69,2.282)],-.286,.072,WHITE,.018)
    plate('SHOULDER_'+s+'_FrontInset',[(side*.77,2.48),(side*.87,2.59),(side*1.0,2.54),(side*.98,2.43)],-.373,.013,DIRT,.006)
    plate('SHOULDER_'+s+'_OrangeVent',[ (side*.81,2.62),(side*.97,2.626),(side*1.021,2.646),(side*.87,2.68) ],-.382,.011,ORANGE,.004)
    plate('SHOULDER_'+s+'_LowerStrap',[(side*.63,2.25),(side*.96,2.25),(side*1.01,2.30),(side*.655,2.32)],-.327,.04,CREAM,.007)
    # Outer shield side details
    cylinder('SHOULDER_'+s+'_ExteriorAxis',(side*1.105,.041,2.485),.080,.028,GUN,'X')
    cylinder('SHOULDER_'+s+'_ExteriorAmber',(side*1.124,.041,2.485),.039,.008,ORANGE,'X')
    for j in range(4):
        beam('SHOULDER_'+s+'_RadialHydraulic_'+str(j),
             (side*.65,.19+j*.018,2.38),(side*.83,.24+j*.018,2.56),.013,METAL)
    # upper arm exposed pivot/core + armor articulation
    loft('ARM_'+s+'_UpperServo',[(1.84,side*.882,.060,.220,.245),(2.11,side*.894,.045,.280,.301),(2.29,side*.904,.075,.285,.280)],DARK,.012)
    plate('ARM_'+s+'_BicepShield',[(side*.775,2.17),(side*.838,2.27),(side*1.045,2.23),(side*1.063,1.99),(side*.833,1.93)],-.186,.081,CERAMIC,.014)
    plate('ARM_'+s+'_BicepInsert',[(side*.858,2.142),(side*.945,2.15),(side*.979,2.026),(side*.876,2.016)],-.277,.018,GUN,.006)
    # Forearm multi-chamber hydraulic cage, large gauntlets
    loft('ARM_'+s+'_ForearmDrive',[(1.31,side*.929,.040,.19,.218),(1.52,side*.91,.015,.256,.283),(1.75,side*.904,-.004,.245,.26)],METAL,.009)
    loft('ARM_'+s+'_ForearmOuterArmor',[(1.35,side*.924,-.01,.245,.260),(1.48,side*.910,-.015,.352,.340),(1.65,side*.902,.016,.339,.349),(1.72,side*.899,.020,.245,.27)],CERAMIC,.015)
    plate('ARM_'+s+'_ForearmFrontalFacing',[(side*.762,1.55),(side*.822,1.684),(side*1.033,1.672),(side*1.068,1.51),(side*.987,1.40),(side*.815,1.40)],-.211,.047,WHITE,.012)
    plate('ARM_'+s+'_ForearmCooling',[(side*.808,1.49),(side*.830,1.615),(side*.849,1.615),(side*.837,1.47)],-.277,.015,DARK,.003)
    plate('ARM_'+s+'_ForearmLaserBar',[(side*.81,1.475),(side*.829,1.605),(side*.847,1.603),(side*.832,1.469)],-.298,.008,RED,.002)
    # hands + 3 jointed individual digits each, not fists/cubes
    cylinder('HAND_'+s+'_WristJoint',(side*.93,.01,1.277),.07,.095,DARK,'Z',12)
    loft('HAND_'+s+'_Palm',[(1.158,side*.93,-.032,.157,.185),(1.234,side*.927,-.022,.170,.183),(1.314,side*.927,-.014,.157,.166)],GUN,.008)
    for digit in range(3):
        x=side*(.86+digit*.067)
        beam('HAND_'+s+'_Finger'+str(digit)+'A',(x,-.114,1.184),(x,-.155,1.105),.021,METAL)
        beam('HAND_'+s+'_Finger'+str(digit)+'B',(x,-.155,1.105),(x,-.142,1.058),.014,DARK)
    beam('HAND_'+s+'_Thumb',(side*1.015,-.006,1.20),(side*1.081,-.083,1.135),.029,METAL)
    # multiple visible hydraulic pistons from upper arm to forearm
    for dy in (-.10,.115):
        beam('ARM_'+s+'_ActuatorBody_'+str(dy),(side*.944,dy,2.13),(side*.947,dy,1.82),.040,DARK)
        beam('ARM_'+s+'_ActuatorRod_'+str(dy),(side*.947,dy,1.82),(side*.929,dy,1.62),.019,GOLD)

# Legs with long shins, heavy faceted boots, authentic broad shoulders/small waist proportion.
for side in (-1,1):
    s='L' if side<0 else 'R'
    cx=side*.407
    # Leg functional interior shafts
    loft('LEG_'+s+'_UpperFrame',[(1.17,cx,.064,.233,.262),(1.49,cx,.085,.242,.310),(1.70,cx,.069,.268,.334)],DARK,.015)
    loft('LEG_'+s+'_ThighArmour',[(1.25,cx,.052,.317,.359),(1.41,cx,.053,.365,.404),(1.62,cx,.075,.398,.408),(1.78,cx,.083,.286,.333)],CERAMIC,.015)
    plate('LEG_'+s+'_FrontThighPanel',[(side*.25,1.49),(side*.296,1.72),(side*.508,1.746),(side*.592,1.58),(side*.520,1.342),(side*.304,1.35)],-.197,.077,WHITE,.014)
    plate('LEG_'+s+'_ThighFaceInset',[(side*.344,1.515),(side*.395,1.67),(side*.501,1.658),(side*.489,1.505)],-.277,.016,CREAM,.004)
    cylinder('LEG_'+s+'_HipOuter',(side*.604,.085,1.68),.138,.064,GUN,'X')
    cylinder('LEG_'+s+'_HipOrangeHub',(side*.643,.085,1.68),.073,.014,ORANGE,'X')
    # knee exoskeleton with armored knee shield
    loft('LEG_'+s+'_KneeBearing',[(1.055,cx,.05,.275,.276),(1.18,cx,.035,.268,.275),(1.252,cx,.041,.286,.283)],GUN,.006)
    plate('LEG_'+s+'_KneeAngularCap',[(side*.27,1.136),(side*.33,1.27),(side*.507,1.27),(side*.569,1.148),(side*.512,1.065),(side*.33,1.060)],-.222,.075,WHITE,.012)
    plate('LEG_'+s+'_KneeInlay',[(side*.343,1.133),(side*.379,1.195),(side*.46,1.195),(side*.478,1.12)],-.304,.011,DARK,.004)
    # exposed metal long shin, sandwich front armor, orange rear pistons
    loft('LEG_'+s+'_ShinChassis',[(.26,cx,.065,.206,.26),(.61,cx,.058,.210,.25),(.90,cx,.067,.252,.29),(1.076,cx,.057,.278,.29)],GUN,.009)
    loft('LEG_'+s+'_ShinCuff',[(.31,cx,.047,.260,.275),(.47,cx,.046,.293,.309),(.88,cx,.050,.296,.30),(.98,cx,.051,.252,.28)],CERAMIC,.018)
    plate('LEG_'+s+'_LongFrontalShinCap',[(side*.284,.905),(side*.328,.977),(side*.501,.973),(side*.55,.87),(side*.51,.421),(side*.41,.336),(side*.312,.467)],-.190,.075,WHITE,.013)
    plate('LEG_'+s+'_ShinVentPlate',[(side*.350,.505),(side*.386,.767),(side*.438,.766),(side*.46,.496)],-.274,.020,DARK,.005)
    for j in range(5):
        z=.537+j*.044
        cuboid('LEG_'+s+'_ShinCoolingGrille_'+str(j),(side*.406,-.308,z),(.058,.015,.013),METAL,.002)
    # external lower leg side wing
    loft('LEG_'+s+'_CalfWing',[(.35,side*.573,.085,.120,.277),(.61,side*.566,.084,.191,.333),(.83,side*.565,.079,.163,.271)],CREAM,.011)
    for side_y in (-.081,.16):
        beam('LEG_'+s+'_HydraulicCase_'+str(side_y),(cx,side_y,.86),(cx,side_y,.41),.040,DARK)
        beam('LEG_'+s+'_HydraulicRod_'+str(side_y),(cx,side_y,.48),(cx,side_y,.27),.019,GOLD)
    # stable 3-point industrial feet, angular foot shell and ankle bracing
    loft('FOOT_'+s+'_MidAnkle',[(.16,cx,-.035,.226,.33),(.31,cx,-.025,.26,.289)],DARK,.012)
    loft('FOOT_'+s+'_Heel',[(.035,cx,.211,.265,.328),(.15,cx,.185,.276,.28),(.23,cx,.136,.194,.20)],METAL,.010)
    loft('FOOT_'+s+'_MainShoe',[(.042,cx,-.148,.351,.563),(.092,cx,-.158,.379,.579),(.202,cx,-.096,.311,.460),(.252,cx,.002,.227,.29)],GUN,.016)
    plate('FOOT_'+s+'_ToeCap',[(side*.217,.05),(side*.239,.125),(side*.299,.189),(side*.522,.188),(side*.593,.126),(side*.597,.046)],-.515,.215,CERAMIC,.015)
    # industrial twin toes and black front grooves
    for j in range(2):
        off=side*(.324+j*.141)
        cuboid('FOOT_'+s+'_ToeRam_'+str(j),(off,-.478,.078),(.126,.205,.105),WHITE,.014)
        cuboid('FOOT_'+s+'_ToeRubber_'+str(j),(off,-.587,.047),(.111,.038,.061),RUBBER if 'RUBBER' in globals() else DARK,.007)
    cuboid('FOOT_'+s+'_RearStabilizer',(cx,.300,.072),(.251,.170,.099),CERAMIC,.011)
    cylinder('FOOT_'+s+'_OuterOrangeAnkle',(side*.565,.046,.324),.053,.013,ORANGE,'X')

# Body armor engraved visual details, service strips, bolts, intake vents, rear actuators.
for side in (-1,1):
    s='L' if side<0 else 'R'
    for pos in [(.32,2.581),(.41,2.375),(.82,2.634),(.98,2.420),(.52,1.543),(.35,1.725),(.48,.552)]:
        x,z=pos
        bolt('Detail_'+s+'_M5_'+str(z),(side*x,-.383 if z>2 else -.286,z),METAL,.010)
    for n in range(4):
        z=2.40+n*.049
        beam('CHEST_ServiceBlackVent_'+s+str(n),(side*.375,-.330,z),(side*.429,-.326,z+.008),.009,DARK,8)
    for z in (2.40,2.47,2.54):
        cuboid('BACK_'+s+'_RearSlottedHeatSink_'+str(z),(side*.19,.31,z),(.047,.043,.029),DARK,.004)
    beam('BACK_'+s+'_SpinalConduit',(side*.226,.269,2.46),(side*.159,.191,1.82),.024,GOLD)
    for j in range(3):
        beam('SHOULDER_'+s+'_BackActuator_'+str(j),(side*(.52+j*.066),.22,2.39),
             (side*(.66+j*.06),.22,2.62),.019,METAL)
    for i in range(4):
        z=.70+i*.053
        cuboid('BACK_'+s+'_ShinVent_'+str(i),(side*.407,.223,z),(.123,.022,.014),DARK,.005)

# Asymmetric integral plasma repeater at L wrist like approved reference, separate muzzle socket.
beam('ARM_L_CarbineSpine',(-1.002,-.016,1.32),(-1.028,-.097,.83),.059,GUN,12)
beam('ARM_L_CarbineCeramicJacket',(-1.055,-.063,1.291),(-1.089,-.08,1.028),.066,CERAMIC,12)
beam('ARM_L_CarbineUpperPiston',(-1.006,-.188,1.229),(-1.028,-.189,.997),.017,GOLD)
cylinder('ARM_L_PlasmaMuzzle',(-1.032,-.097,.811),.093,.08,METAL,'Z')
cylinder('ARM_L_PlasmaEmitter',(-1.032,-.097,.765),.049,.018,RED,'Z')
for j in range(3):
    cuboid('ARM_L_GunBarrelVent'+str(j),(-.967+j*.03,-.132,.895),(.015,.026,.086),DARK,.003)

# Small separate attachment empties for later weapon, FX, target and animation sockets.
for name,xyz in [
    ('SOCKET_CoreHitPoint',(0,-.515,2.295)),
    ('SOCKET_RobotHead',(0,0,2.86)),
    ('SOCKET_LeftHand',(-.93,-.02,1.20)),
    ('SOCKET_RightHand',(.93,-.02,1.20)),
    ('SOCKET_LeftMuzzle',(-1.032,-.097,.727)),
    ('SOCKET_Eyes',(0,-.32,2.94)),
    ('SOCKET_FootL',(-.407,-.12,0)),
    ('SOCKET_FootR',(.407,-.12,0)),
]:
    empty=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(empty)
    empty.empty_display_size=.06
    empty.location=xyz;empty.parent=root
    empty[name]='semantic_anchor'

# Camera 3/4 to show depth, second cameras for reference views.
def look(obj,xyz):
    obj.rotation_euler=(Vector(xyz)-obj.location).to_track_quat('-Z','Y').to_euler()
def camera(name,loc,target,ortho):
    c=bpy.data.cameras.new(name);c.type='ORTHO';c.ortho_scale=ortho
    ob=bpy.data.objects.new(name,c);bpy.context.collection.objects.link(ob)
    ob.location=loc;look(ob,target);return ob
front=camera('CAM_G03_StudioFront',(4.6,-8.8,3.75),(0,0,1.59),3.90)
back=camera('CAM_G03_Back',(-4.4,8.5,3.75),(0,0,1.61),3.90)
sidecam=camera('CAM_G03_Side',(8.8,-.15,3.7),(0,0,1.60),3.85)
scene.camera=front

def spot(name,xyz,power,radius,color):
    l=bpy.data.lights.new(name,'POINT');l.energy=power;l.shadow_soft_size=radius;l.color=color
    obj=bpy.data.objects.new(name,l);bpy.context.collection.objects.link(obj);obj.location=xyz
spot('LIGHT_StudioKey',(-3.5,-4.9,6.5),1000,2.0,(.82,.89,1.0))
spot('LIGHT_StudioFill',(3,-5.5,3.8),500,2.5,(.57,.70,1.0))
spot('LIGHT_Rim',(2,4.2,5.0),1100,1.5,(1.0,.54,.30))
spot('LIGHT_Edge',(-4.6,1.1,3.3),400,2.0,(.20,.57,1.0))
scene['authoring']='procedural hard-surface original Blender 3D geometry referencing user-approved G03 imagery'
scene['deliverable']='G03 V4 inspectable Blender / GLB pre-rig mesh'
scene['not_yet']='final production art, physically baked PBR textures, animated armature, Unity import, Android QA'
result={
    'meshes':len([a for a in bpy.data.objects if a.type=='MESH']),
    'anchors':len([a for a in bpy.data.objects if a.name.startswith('SOCKET_')]),
    'materials':len(bpy.data.materials),
    'hero_dimension_m':{'height':3.26,'width_approx':2.25},
    'has_bone_rig':False,
    'model_reference':'G03_robot_front_reference.png and G03_robot_back_reference.png',
}