#!/usr/bin/env python3
"""Convert the authored V5 Blender road geometry into a self-contained glTF 2.0 GLB
with *genuine photographic* ambientCG CC0 albedo, NormalGL and roughness maps.

Input is the 3D Jutsu V5 GLB: no source terrain/model or OSM line is altered.
Only the road/kerb/footpath/embankment/drain nodes are retained as renderable meshes.
All 8 study-only toy-ball trees and untextured 518x597m DEM mesh are EXCLUDED.
Tiling repeats per-world-metre with authored UV, not stretching one photo 87m.
The site width/road grade are unverified visual-study assumptions; NOT final art.
"""
from pathlib import Path
from io import BytesIO
import json,struct,zipfile,copy,hashlib
from PIL import Image
ROOT=Path("/home/user")
source=ROOT/"es_wuhan_v5.glb"
out=ROOT/"Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1.glb"
jpgroot=ROOT/"es_pbr_src"
raw=source.read_bytes()
assert raw[:4]==b'glTF'
njson,jtype=struct.unpack_from("<II",raw,12)
assert jtype==0x4e4f534a
obj=json.loads(raw[20:20+njson])
nbin,btype=struct.unpack_from("<II",raw,20+njson)
assert btype==0x004e4942
binbuf=bytearray(raw[20+njson+8:20+njson+8+nbin])
assert len(binbuf)==nbin

# Keep only the useful independently editable scene meshes.
keep_starts=("ES_CastIron_","ES_Concrete_Kerb_","ES_CutPaving_",
             "ES_Road_OSM","ES_Walk_","ES_V5_Embankment")
selected=[node for node in obj["nodes"] if node["name"].startswith(keep_starts)
          and "mesh" in node]
assert len(selected)==12,(len(selected),[x["name"] for x in selected])
mindices=[node["mesh"] for node in selected]
oldmeshes=obj["meshes"]
newmeshes=[copy.deepcopy(oldmeshes[m]) for m in mindices]
nodes=[]
for i,node in enumerate(selected):
    node=copy.deepcopy(node);node["mesh"]=i;nodes.append(node)
doc={
 "asset":{"version":"2.0","generator":"English Strike CC0 PhotoPBR module 2026-10-21"},
 "scene":0,
 "scenes":[{"name":"Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1","nodes":list(range(len(nodes))),
            "extras":{"not_surveyed":True,"osm":"way 105570787; © OpenStreetMap contributors, ODbL",
            "native_srtm_dem_resolution_m":30,"source_grade":"artist interpolation from SRTM endpoints",
            "not_final":"No terrain/trees/buildings included; NOT photographed Wuhan facades or Unity-tested"}}],
 "nodes":nodes,"meshes":newmeshes,
 "buffers":[{"byteLength":0}],
 "bufferViews":copy.deepcopy(obj["bufferViews"]),
 "accessors":copy.deepcopy(obj["accessors"]),
 "materials":[],
 "textures":[],"images":[],"samplers":[{"wrapS":10497,"wrapT":10497,"magFilter":9729,"minFilter":9987}]
}
# Original GLB material notes retained: the assigned textures are licensed CC0 derivatives.
def photo_tex(tex_id,part,size=768):
    z=zipfile.ZipFile(jpgroot/(tex_id+".zip"))
    name=f"{tex_id}_1K-JPG_{part}.jpg"
    im=Image.open(BytesIO(z.read(name))).convert("RGB")
    im=im.resize((size,size),Image.Resampling.LANCZOS)
    if part=="Roughness":
        mask=Image.new("RGB",im.size)
        # glTF metallicRoughness channels: G=roughness, B=metallic(0).
        mask.putdata([(0,p[0],0) for p in im.getdata()])
        im=mask
    io=BytesIO()
    im.save(io,format="JPEG",quality=84,optimize=True,subsampling=0)
    return io.getvalue()
def blob(data,target=None):
    while len(binbuf)%4:binbuf.append(0)
    o=len(binbuf);binbuf.extend(data)
    view={"buffer":0,"byteOffset":o,"byteLength":len(data)}
    if target:view["target"]=target
    idx=len(doc["bufferViews"]);doc["bufferViews"].append(view);return idx
def texture(data,name):
    view=blob(data)
    iid=len(doc["images"])
    doc["images"].append({"name":name,"mimeType":"image/jpeg","bufferView":view})
    tid=len(doc["textures"])
    doc["textures"].append({"sampler":0,"source":iid})
    return tid
def mat_pbr(name,base,normal,rough,normal_scale=.85):
    ids=[texture(photo_tex(name,part),f"{name}_{part}_CC0") for part in ("Color","NormalGL","Roughness")]
    return {
        "name":name+"_PhotoPBR_CC0",
        "pbrMetallicRoughness":{
            "baseColorFactor":[1,1,1,1],
            "baseColorTexture":{"index":ids[0]},
            "metallicFactor":0,
            "roughnessFactor":1.0,
            "metallicRoughnessTexture":{"index":ids[2]}
        },
        "normalTexture":{"index":ids[1],"scale":normal_scale},
        "doubleSided":False
    }
doc["materials"]=[
    mat_pbr("Asphalt033",None,None,None),
    mat_pbr("Concrete048",None,None,None),
    {"name":"Roadside_Earth_StudyOnly_NoPhotoYet",
       "pbrMetallicRoughness":{"baseColorFactor":[.22,.25,.19,1],"metallicFactor":0,"roughnessFactor":.96},
       "doubleSided":True},
    {"name":"CastIron_Drainage_Rough",
       "pbrMetallicRoughness":{"baseColorFactor":[.14,.15,.15,1],"metallicFactor":.44,"roughnessFactor":.66}},
]
# Every primitive gets independent planar UVs following world east/south co-ordinates.
# Blender -> glTF export points: +X east, -Z south. Metre-scale tiling is explicit.
for n,mesh in zip(nodes,newmeshes):
    name=n["name"]
    if "Road_OSM" in name:mat=0;metres=3.4
    elif "Embankment" in name:mat=2;metres=4.6
    elif "CastIron" in name:mat=3;metres=2.0
    elif "Kerb" in name:mat=1;metres=1.25
    else:mat=1;metres=1.65
    for pr in mesh["primitives"]:
        pr["material"]=mat
        aid=pr["attributes"]["POSITION"]
        a=doc["accessors"][aid]
        view=doc["bufferViews"][a["bufferView"]]
        off=view.get("byteOffset",0)+a.get("byteOffset",0)
        stride=view.get("byteStride",12)
        assert a["componentType"]==5126 and a["type"]=="VEC3"
        data=bytearray()
        for i in range(a["count"]):
            x,y,z=struct.unpack_from("<fff",binbuf,off+i*stride)
            # real-world repeat; GLS UV convention maps t upward, base images tile seamlessly
            data.extend(struct.pack("<ff",x/metres,z/metres))
        vi=blob(data,target=34962)
        ui=len(doc["accessors"])
        doc["accessors"].append({"bufferView":vi,"componentType":5126,"count":a["count"],"type":"VEC2"})
        pr["attributes"]["TEXCOORD_0"]=ui
doc["buffers"][0]["byteLength"]=len(binbuf)
jraw=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode("utf-8")
while len(jraw)%4:jraw+=b' '
while len(binbuf)%4:binbuf.append(0)
doc["buffers"][0]["byteLength"]=len(binbuf)
# JSON value buffer length not changed due byte padding? rebuild for strict consistency
jraw=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode("utf-8")
while len(jraw)%4:jraw+=b' '
complete=struct.pack("<4sII",b"glTF",2,12+8+len(jraw)+8+len(binbuf))
complete+=struct.pack("<II",len(jraw),0x4e4f534a)+jraw
complete+=struct.pack("<II",len(binbuf),0x004e4942)+binbuf
out.write_bytes(complete)
# Independent checks
h,l,v=struct.unpack_from("<4sII",complete,0)
assert h==b"glTF" and l==2 and v==len(complete)
assert len(doc["meshes"])==12 and len(doc["images"])==6
assert all("TEXCOORD_0" in p["attributes"] for m in doc["meshes"] for p in m["primitives"])
tris=sum(doc["accessors"][p["indices"]]["count"]//3 for m in doc["meshes"] for p in m["primitives"])
report={"output":str(out),"bytes":len(complete),"sha256":hashlib.sha256(complete).hexdigest(),
        "rendered_nodes":len(nodes),"triangles":tris,"materials":len(doc["materials"]),
        "CC0_photographic_embedded_images":len(doc["images"]),
        "all_render_primitives_uv0":True,"includes_original_terrain":False,"includes_study_toy_trees":False,
        "road_OSM_way":105570787,"actual_unity_validation":False,"photo_realism_accepted":False}
(ROOT/"es_road_pbr_report.json").write_text(json.dumps(report,indent=2))
print(json.dumps(report))
