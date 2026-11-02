# English Strike: reversible Wuhan-inspired street context R8 (Blender 5.2).
# Original shopfront R7 objects are preserved. Not a surveyed reconstruction.
import bpy, math, random
from mathutils import Vector
S=bpy.context.scene
PREFIX="ES_R8_"
assert not any(o.name.startswith(PREFIX) for o in S.objects), "R8 already installed; stop to avoid duplicates"
random.seed(8102)
def material(name,rgba,rough=.8,metal=0,noise=0):
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes=True
    n=m.node_tree.nodes; n.clear(); l=m.node_tree.links
    out=n.new("ShaderNodeOutputMaterial"); p=n.new("ShaderNodeBsdfPrincipled")
    p.inputs["Base Color"].default_value=(*rgba,1);p.inputs["Roughness"].default_value=rough;p.inputs["Metallic"].default_value=metal
    l.new(p.outputs["BSDF"],out.inputs["Surface"])
    if noise:
        tex=n.new("ShaderNodeTexNoise");tex.inputs["Scale"].default_value=noise;tex.inputs["Detail"].default_value=2.0
        bump=n.new("ShaderNodeBump");bump.inputs["Strength"].default_value=.15;bump.inputs["Distance"].default_value=.015
        l.new(tex.outputs["Fac"],bump.inputs["Height"]);l.new(bump.outputs["Normal"],p.inputs["Normal"])
    return m
m_asphalt=material("ES_R8_Asphalt",(0.075,0.079,0.083),.94,noise=140)
m_paving=material("ES_R8_Sidewalk",(0.33,0.32,0.30),.9,noise=90)
m_wall1=material("ES_R8_LimePlaster",(0.48,0.45,0.39),.92,noise=24)
m_wall2=material("ES_R8_OldBrick",(0.28,0.23,0.21),.9,noise=45)
m_concrete=material("ES_R8_Concrete",(0.25,0.25,0.24),.92,noise=90)
m_frame=material("ES_R8_CharcoalMetal",(0.085,0.10,0.11),.48,.5)
m_glass=material("ES_R8_DarkGlass",(0.075,0.12,0.14),.18,.18)
m_copper=material("ES_R8_AgedCopper",(0.25,0.19,0.13),.45,.68)
m_sign1=material("ES_R8_DeepTeal",(0.055,0.19,0.19),.7)
m_sign2=material("ES_R8_FadedOchre",(0.40,0.26,0.12),.75)
m_roof=material("ES_R8_RoofSlate",(0.10,0.12,0.13),.82,noise=50)
m_roadpaint=material("ES_R8_RoadPaint",(0.66,0.62,0.49),.95)
m_white=material("ES_R8_Crosswalk",(0.68,0.68,0.64),.94)
m_green=material("ES_R8_OxidizedGreen",(0.10,0.18,0.13),.8)
def box(name,xyz,dim,mat,bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=xyz)
    o=bpy.context.object;o.name=PREFIX+name
    o.dimensions=dim
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(mat)
    if bevel:
        b=o.modifiers.new("Small manufactured edge","BEVEL");b.width=bevel;b.segments=1
        b.affect='EDGES'
        o.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
    return o
# Ground plane and kerb: road travels along X; facades face negative Y.
box("Road_17m",(0,-13.5,-.19),(38,17,.22),m_asphalt,.02)
for side in (-1,1):
    box("Pavement_Ext_"+str(side),(side*8.15,-3.48,-.045),(8.3,3.2,.16),m_paving,.018)
    box("Kerb_"+str(side),(side*8.15,-5.0,-.09),(8.3,.25,.30),m_concrete,.018)
for x in range(-18,19,4):
    box("RoadDash_"+str(x),(x,-13.5,-.073),(2.0,.10,.007),m_roadpaint)
for x in [-2.4,-1.2,0,1.2,2.4]:
    box("Zebra_"+str(x),(x,-8.2,-.072),(.62,4.4,.007),m_white)
# Neighbouring facades are clearly separate fictional buildings, not copied main house.
def shop(side, cx, width, height, wall, sign, floors):
    tag="L" if side<0 else "R"; front=-2.48; depth=4.5
    box(tag+"_Mass",(cx,-.1,height/2),(width,depth,height),wall,.06)
    box(tag+"_Base",(cx,front-.02,.48),(width+.08,.13,.96),m_concrete,.02)
    box(tag+"_Cornice",(cx,front-.08,height-.22),(width+.22,.35,.20),m_copper,.025)
    box(tag+"_Parapet",(cx,front+.25,height+.22),(width+.14,.45,.52),m_roof,.025)
    box(tag+"_ShopSign",(cx,front-.14,3.0),(width-.5,.13,.64),sign,.02)
    box(tag+"_SignEdge",(cx,front-.225,2.64),(width-.5,.045,.06),m_copper)
    # Street level: three inset-looking bays with slim mullions, no floating door boxes.
    for k in range(3):
        x=cx+(k-1)*(width/3)
        box(tag+"_ShopGlass_"+str(k),(x,front-.09,1.55),(width/3-.20,.07,1.85),m_glass,.02)
        box(tag+"_GlassSill_"+str(k),(x,front-.145,.63),(width/3-.18,.12,.08),m_frame)
        box(tag+"_Mullion_"+str(k),(x+width/6-.08,front-.18,1.55),(.065,.12,1.95),m_frame)
    for floor in range(1,floors):
        z=3.6+(floor-1)*2.55
        box(tag+"_FloorBand_"+str(floor),(cx,front-.07,z-.45),(width+.10,.20,.13),m_concrete)
        for k in range(3):
            x=cx+(k-1)*(width/3)
            box(tag+"_Window_"+str(floor)+"_"+str(k),(x,front-.115,z+.47),(width/3-.52,.08,1.35),m_glass,.025)
            box(tag+"_WindowSill_"+str(floor)+"_"+str(k),(x,front-.22,z-.23),(width/3-.43,.22,.095),m_copper)
            box(tag+"_WindowSplit_"+str(floor)+"_"+str(k),(x,front-.20,z+.47),(.075,.15,1.42),m_frame)
    # Real thickness on the awning and visible supports.
    box(tag+"_Awning",(cx,front-.65,2.37),(width-.52,1.15,.12),m_roof,.035)
    for k in [-1,1]:
        box(tag+"_AwningBracket_"+str(k),(cx+k*(width/2-.48),front-.6,2.14),(.065,1.03,.35),m_frame)
    # rainwater downpipe
    box(tag+"_Drainpipe",(cx+width/2-.18,front-.24,height/2),(.075,.085,height),m_copper,.015)
shop(-1,-8.0,7.6,10.0,m_wall1,m_sign1,3)
shop(1,8.0,7.6,7.9,m_wall2,m_sign2,2)
# Low street furniture, deliberately limited so the storefront remains the focus.
for i,x in enumerate([-10.7,-6.4,6.5,10.8]):
    box("Bollard_"+str(i),(x,-4.8,.49),(.16,.16,.98),m_frame,.04)
    box("BollardCap_"+str(i),(x,-4.8,.98),(.19,.19,.06),m_copper,.02)
for i,x in enumerate([-11.0,11.0]):
    box("LampPost_"+str(i),(x,-4.65,2.8),(.15,.15,5.6),m_frame,.035)
    box("LampArm_"+str(i),(x,-5.1,5.4),(.10,1.0,.10),m_frame,.02)
    box("LampHead_"+str(i),(x,-5.55,5.38),(.55,.25,.12),m_copper,.025)
# Eye-height inspection camera; original CAM_Main is untouched.
camdata=bpy.data.cameras.new(PREFIX+"StreetEyeLens")
cam=bpy.data.objects.new(PREFIX+"CAM_StreetEye",camdata);S.collection.objects.link(cam)
cam.location=(1.2,-20.5,1.72)
target=Vector((0,-1.9,3.6));cam.rotation_euler=(target-Vector(cam.location)).to_track_quat('-Z','Y').to_euler()
camdata.lens=24;camdata.clip_end=250
S.camera=cam
S.render.engine="BLENDER_EEVEE"
S.render.resolution_x=800;S.render.resolution_y=450;S.render.resolution_percentage=100
S.render.image_settings.media_type="IMAGE";S.render.image_settings.file_format="PNG"
S.view_settings.view_transform="AgX"
result={"revision_intent":"R8 eye-level street context; no existing mesh replaced","new_meshes":len([o for o in S.objects if o.name.startswith(PREFIX) and o.type=='MESH']),"new_materials":len([m for m in bpy.data.materials if m.name.startswith(PREFIX)]),"camera":cam.name,"total_meshes":len([o for o in S.objects if o.type=='MESH'])}
