# R9: portable, generated albedo maps for R8 street modules.
# Blender 5.2. Keep all earlier geometry, add 256px deterministic packed images.
import bpy, math, random
s=bpy.context.scene
assert bpy.data.objects.get("ES_R8_CAM_StreetEye"),"R8 source missing"
names={"ES_R8_Asphalt":(0.079,0.083,0.088),"ES_R8_LimePlaster":(0.47,0.445,0.395),"ES_R8_OldBrick":(0.29,0.235,0.205),"ES_R8_Concrete":(0.265,0.26,0.25),"ES_R8_RoofSlate":(0.112,0.128,0.135)}
def clip(x):return max(.008,min(.95,x))
for i,(name,base) in enumerate(names.items()):
    mat=bpy.data.materials[name]
    imgname=name+"_Albedo256"
    assert bpy.data.images.get(imgname) is None,"image exists, stop"
    img=bpy.data.images.new(imgname,width=256,height=256,alpha=True)
    rng=random.Random(1000+i*17)
    pixels=[]
    for y in range(256):
        for x in range(256):
            grain=(rng.random()-.5)
            coarse=math.sin((x+23)*.092+math.sin(y*.039))*math.sin((y+3)*.072)
            stain=.5+.5*math.sin(x*.027+y*.013)
            if name.endswith("OldBrick"):
                row=y//10
                stagger=5 if row%2 else 0
                mortar=(y%10==0 or (x+stagger)%20==0)
                delta=(-.09 if mortar else .014*grain+.025*coarse)
            elif name.endswith("Asphalt"):
                delta=.024*grain+.015*coarse-.013*stain
            elif name.endswith("LimePlaster"):
                delta=.028*grain+.024*coarse-.025*stain
            elif name.endswith("RoofSlate"):
                seam=(y%16<2)
                delta=(-.042 if seam else .018*grain+.014*coarse)
            else:
                delta=.027*grain+.020*coarse-.014*stain
            pixels.extend((clip(base[0]+delta),clip(base[1]+delta),clip(base[2]+delta),1))
    img.pixels.foreach_set(pixels)
    img.file_format="PNG";img.pack()
    nodes=mat.node_tree.nodes;links=mat.node_tree.links
    p=next(n for n in nodes if n.type=="BSDF_PRINCIPLED")
    tex=nodes.new("ShaderNodeTexImage");tex.name="ES_R9_PackedAlbedo";tex.image=img
    links.new(tex.outputs["Color"],p.inputs["Base Color"])
result={"packed_albedos":[{"name":n,"image":n+"_Albedo256","packed":bool(bpy.data.images[n+"_Albedo256"].packed_file)} for n in names],"mesh_count":len([o for o in s.objects if o.type=="MESH"])}
