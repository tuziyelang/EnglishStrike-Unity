"""G03 Phase 3 art iteration: detail existing editable mechanical model, no merge/build.
Authoring assumes Higgsfield 3D Jutsu 3D project revision 2 with ~91 part meshes.
"""
import bpy, math
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

s=bpy.context.scene
# Enlarge the existing 2.25-m prototype to the ~3 m height of the approved G-03 brief.
for o in bpy.data.objects:
    if o.type=='MESH' and (o.name.startswith('HERO_') or o.name.startswith('G03_')):
        o.location *= 1.30
        o.scale *= 1.30

def material(name,col,met=.55,rough=.36,em=0):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color=(*col,1);m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Base Color'].default_value=(*col,1)
    p.inputs['Metallic'].default_value=met;p.inputs['Roughness'].default_value=rough
    if em:
        p.inputs['Emission Color'].default_value=(*col,1)
        p.inputs['Emission Strength'].default_value=em
    return m
white=material('G03v3_WhiteCeramic',(.91,.93,.91),.46,.30)
edge=material('G03v3_WarmTitanium',(.51,.55,.57),.83,.30)
black=material('G03v3_DeepGraphite',(.037,.050,.061),.75,.36)
red=material('G03v3_EnergyRed',(1.0,.017,.013),.13,.15,6)
orange=material('G03v3_IndustrialAmber',(.97,.37,.029),.5,.25,2)
glass=material('G03v3_GlassShell',(.18,.205,.21),.5,.24)

def weighted(o,b=.009):
    if b:
        md=o.modifiers.new('G03_MachinedBevel','BEVEL');md.width=b;md.segments=2
    md=o.modifiers.new('G03_WeightedNormals','WEIGHTED_NORMAL');md.keep_sharp=True
    return o

def box(name,p,dim,mat,bevel=.009):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object;o.name=name;o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(mat);weighted(o,bevel)
    return o

def cylinder(name,p,radius,depth,mat,axis='X',vertices=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius,depth=depth,location=p)
    o=bpy.context.object;o.name=name
    if axis=='X':o.rotation_euler=(0,math.pi/2,0)
    elif axis=='Y':o.rotation_euler=(math.pi/2,0,0)
    o.data.materials.append(mat);weighted(o,.005)
    return o

def rod(name,a,b,r,mat):
    a,b=Vector(a),Vector(b);d=b-a
    bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=d.length,location=(a+b)/2)
    o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat('Z','Y').to_euler()
    o.data.materials.append(mat);return o

def convex_armor(name, rings,mat,bevel=.009):
    # 8 points in each x-y cross section, and a loft along z. Hull has genuine
    # varying cross-sections rather than a collection of unshaped cubic primitives.
    verts=[]
    pts=[(-.66,-.85),(.66,-.85),(1,-.45),(1,.45),(.66,.85),(-.66,.85),(-1,.45),(-1,-.45)]
    for cx,cy,z,hw,hd in rings:
        verts.extend([(cx+hw*x,cy+hd*y,z) for x,y in pts])
    faces=[]
    for k in range(len(rings)-1):
        for i in range(8):
            a=8*k+i;b=8*k+(i+1)%8
            faces.append((a,b,b+8,a+8))
    faces.append(tuple(range(7,-1,-1)))
    faces.append(tuple(8*(len(rings)-1)+i for i in range(8)))
    mesh=bpy.data.meshes.new(name+'_Mesh');mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
    o.data.materials.append(mat);weighted(o,bevel)
    return o

def pointed_plate(name,points,y,thickness,mat):
    # Independent, front-facing real panel, with non-rectangular armor shape.
    n=len(points);verts=[(x,y-thickness/2,z) for x,z in points]+[(x,y+thickness/2,z) for x,z in points]
    poly=[Vector((x,0,z)) for x,z in points]
    tris=tessellate_polygon([poly])
    faces=[]
    for tri in tris:
        ids=[int(v) if isinstance(v,int) else min(range(n),key=lambda k:(poly[k]-v).length_squared) for v in tri]
        faces.append(tuple(ids[::-1]));faces.append(tuple(k+n for k in ids))
    for i in range(n):j=(i+1)%n;faces.append((i,j,j+n,i+n))
    mesh=bpy.data.meshes.new(name+'_Mesh');mesh.from_pydata(verts,[],faces);mesh.update()
    o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o)
    o.data.materials.append(mat);weighted(o,.005)
    return o

# Torso covers former flat plates; stepped exoskeleton, taper from heroic shoulders to narrow belly.
convex_armor('G03v3_HERO_ExoskeletonTorso',[(0,0,1.79,.31,.205),(0,0,2.08,.46,.31),(0,.018,2.39,.52,.31),(0,.02,2.50,.35,.22)],black,.024)
convex_armor('G03v3_White_CollarUpper',[(0,-.045,2.40,.40,.32),(0,-.023,2.55,.32,.26),(0,-.03,2.59,.28,.22)],white,.011)
# Four major chest armor petals form a thick, sloped housing for a red power core.
for sign in (-1,1):
    S='L' if sign<0 else 'R'
    pointed_plate('G03v3_Chest_Pectoral_'+S,[(sign*.115,2.355),(sign*.205,2.505),(sign*.44,2.465),(sign*.48,2.295),(sign*.34,2.10),(sign*.17,2.12)],-.385,.060,white)
    pointed_plate('G03v3_Breastplate_Inset_'+S,[(sign*.22,2.38),(sign*.30,2.4),(sign*.40,2.26),(sign*.26,2.18)],-.425,.030,edge)
    box('G03v3_Pectoral_Red_'+S,(sign*.325,-.455,2.317),(.145,.028,.035),red,.004)
convex_armor('G03v3_AbdomenArmor',[(0,-.05,1.68,.28,.18),(0,-.05,1.86,.315,.20),(0,-.05,1.98,.27,.21)],white,.012)
for i in range(4):
    box('G03v3_CoreAbdominalRib'+str(i),(0,-.294,1.72+i*.077),(.40-i*.023,.031,.025),black,.008)
# Core socket is visibly recessed black ring and hexagonal emissive glass.
cylinder('G03v3_CoreOuterSocket',(0,-.475,2.245),.145,.049,black,'Y',24)
cylinder('G03v3_CoreTitaniumRing',(0,-.515,2.245),.126,.030,edge,'Y',24)
cylinder('G03v3_CoreWeakPoint',(0,-.537,2.245),.095,.015,red,'Y',8)
cylinder('G03v3_CoreInnerRed',(0,-.55,2.245),.044,.016,red,'Y',6)
# Head: small combat visor between massive overhead shoulder pods.
convex_armor('G03v3_HelmetArmor',[(0,-.024,2.595,.192,.208),(0,-.03,2.745,.230,.230),(0,-.02,2.855,.166,.177)],white,.014)
pointed_plate('G03v3_VisorBrow',[(-.18,2.77),(-.135,2.84),(.135,2.84),(.18,2.77),(.15,2.72),(-.15,2.72)],-.255,.034,black)
box('G03v3_Optic_Glass',(0,-.286,2.747),(.270,.018,.074),black,.014)
for sign in (-1,1):
    S='L' if sign<0 else 'R'
    cylinder('G03v3_RedEye_'+S,(sign*.084,-.304,2.76),.043,.008,red,'Y',12)
    box('G03v3_CheekArmor_'+S,(sign*.199,-.196,2.654),(.076,.085,.144),white,.012)
    box('G03v3_AntennaBase_'+S,(sign*.20,-.004,2.864),(.034,.035,.043),black,.004)
    rod('G03v3_RadioAntenna_'+S,(sign*.2,0,2.86),(sign*.22,-.02,3.04),.012,black)
    box('G03v3_RadioLED_'+S,(sign*.22,-.02,3.043),(.031,.035,.028),red,.004)
# Articulated shoulder pod housing: flared top/capped front rather than cuboids.
for sign in (-1,1):
    S='L' if sign<0 else 'R';cx=sign*.73
    convex_armor('G03v3_Shoulder_Housing_'+S,[(cx,-.012,2.265,.30,.22),(cx,-.025,2.49,.36,.265),(cx,-.005,2.68,.32,.24),(cx,0,2.72,.275,.205)],white,.018)
    pointed_plate('G03v3_Shoulder_RaisedShield_'+S,[(cx-sign*.28,2.56),(cx-sign*.30,2.40),(cx-sign*.21,2.31),(cx+sign*.17,2.30),(cx+sign*.32,2.47),(cx+sign*.29,2.625),(cx+sign*.09,2.65)],-.30,.05,white)
    box('G03v3_Shoulder_CharcoalVent_'+S,(cx,-.34,2.52),(.275,.035,.074),black,.006)
    box('G03v3_Shoulder_AmberIndicator_'+S,(cx,-.364,2.521),(.127,.014,.018),orange,.004)
    cylinder('G03v3_Shoulder_OuterJoint_'+S,(sign*1.06,-.014,2.37),.115,.07,black,'X')
    cylinder('G03v3_Shoulder_AmberAxle_'+S,(sign*1.115,-.014,2.37),.069,.020,orange,'X')
    # Upper biceps exposed pistons, articulated forearms
    rod('G03v3_BicepPiston_'+S,(sign*.84,-.13,2.29),(sign*.89,-.16,1.93),.052,edge)
    cylinder('G03v3_ElbowAxle_'+S,(sign*.925,-.04,1.93),.105,.11,black,'X')
    convex_armor('G03v3_ForearmArmor_'+S,[(sign*.925,-.065,1.28,.145,.19),(sign*.915,-.080,1.52,.18,.23),(sign*.92,-.070,1.79,.17,.205)],white,.014)
    pointed_plate('G03v3_ArmFrontShield_'+S,[(sign*.78,1.70),(sign*.81,1.50),(sign*.86,1.27),(sign*1.035,1.22),(sign*1.075,1.62),(sign*1.025,1.77)],-.295,.035,white)
    box('G03v3_Arm_RedStrike_'+S,(sign*.934,-.323,1.485),(.024,.019,.260),red,.003)
    # hands, compact mechanical four-claw visual
    convex_armor('G03v3_Palm_'+S,[(sign*.935,-.05,1.06,.128,.13),(sign*.935,-.05,1.21,.143,.14)],black,.009)
    for j in range(3):
        rod('G03v3_Finger_'+S+str(j),(sign*(.855+j*.073),-.168,1.085),(sign*(.846+j*.077),-.213,.95),.022,edge)
# Narrow pelvis, oversized knee armor and long plated mechanical legs.
convex_armor('G03v3_HipFrame',[(0,0,1.315,.34,.21),(0,0,1.49,.41,.225),(0,0,1.66,.30,.195)],black,.013)
pointed_plate('G03v3_Pelvis_CenterShield',[(-.23,1.55),(-.12,1.69),(.13,1.69),(.23,1.55),(.14,1.34),(-.14,1.34)],-.273,.05,white)
for sign in (-1,1):
    S='L' if sign<0 else 'R';cx=sign*.38
    cylinder('G03v3_HipPivot_'+S,(sign*.47,0,1.50),.16,.12,black,'X')
    convex_armor('G03v3_ThighShield_'+S,[(cx,-.005,.92,.19,.20),(cx,-.01,1.17,.215,.25),(cx,-.03,1.42,.20,.21)],white,.015)
    pointed_plate('G03v3_ThighFrontFacet_'+S,[(cx-sign*.16,1.32),(cx+sign*.125,1.38),(cx+sign*.19,1.12),(cx+sign*.09,1.02),(cx-sign*.17,1.08)],-.28,.035,white)
    cylinder('G03v3_KneeJoint_'+S,(cx,0,.89),.16,.19,black,'X')
    convex_armor('G03v3_KneeArmor_'+S,[(cx,-.04,.82,.198,.23),(cx,-.05,.95,.205,.25),(cx,-.06,1.03,.157,.22)],white,.012)
    convex_armor('G03v3_CalfExo_'+S,[(cx,.002,.28,.13,.16),(cx,0,.43,.19,.23),(cx,0,.70,.175,.215),(cx,-.005,.84,.13,.17)],black,.010)
    pointed_plate('G03v3_ShinFace_'+S,[(cx-sign*.15,.70),(cx-sign*.155,.45),(cx-sign*.10,.28),(cx+sign*.14,.27),(cx+sign*.185,.45),(cx+sign*.16,.75)],-.225,.045,white)
    box('G03v3_ShinAmber_'+S,(cx,-.254,.51),(.028,.017,.18),orange,.004)
    cylinder('G03v3_AnkleJoint_'+S,(cx,0,.23),.12,.16,black,'X')
    convex_armor('G03v3_FootBody_'+S,[(cx,-.085,.09,.22,.325),(cx,-.045,.17,.19,.24)],black,.006)
    pointed_plate('G03v3_FootUpper_'+S,[(cx-sign*.18,.16),(cx+sign*.18,.16),(cx+sign*.20,.08),(cx+sign*.14,.03),(cx-sign*.16,.03)],-.38,.055,white)
    box('G03v3_HeelPlate_'+S,(cx,.19,.08),(.30,.17,.11),edge,.009)
# Wrist-mounted energy gun on left arm, not a generic cuboid blaster.
rod('G03v3_WristGun_Barrel',(-.97,-.22,1.55),(-1.03,-.22,1.07),.068,black)
rod('G03v3_WristGun_Shroud',(-.975,-.25,1.40),(-1.020,-.25,1.13),.078,edge)
cylinder('G03v3_WristGun_Emitter',(-1.03,-.22,1.065),.080,.042,red,'Z',20)
# Retarget old camera, keep directional studio lights.
cam=bpy.data.objects['CAM_main']
cam.location=(3.80,-7.20,3.52)
target=Vector((0,-.02,1.53));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=4.0
s.camera=cam;s.render.resolution_x=640;s.render.resolution_y=750;s.render.resolution_percentage=100
s.view_settings.view_transform='AgX'
s['prototype']='G03 V3: detailed tapered 3D exoskeleton; original approved G03 reference (not image texture)'
s['animation']='independent geometry parts; rigging / animations not completed'
result={'mesh_objects':sum(o.type=='MESH' for o in bpy.data.objects),'new_panels':sum(o.name.startswith('G03v3_') for o in bpy.data.objects),'scene_revision_note':'v3 visual prototype, no Unity testing'}