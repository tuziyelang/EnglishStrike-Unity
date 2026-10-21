#!/usr/bin/env python3
"""Reassemble verified Wuhan Snake Hill + East Road Blender scene study.
Does not import to Unity; compressed GLB is for art review only.
"""
from pathlib import Path
import hashlib,lzma,json,struct
ROOT=Path(__file__).resolve().parent
STEM="WuhanSnakeHill_EastRoad_SurfaceStudy_v4.glb.xz"
EXPECTED_PARTS=[70000,70000,16516]
EXPECTED_XZ_SHA="0c83a43766a34f353456f1acbefaf46963a7e39ac58c9433adaadd447e2e7683"
EXPECTED_GLB_SHA="7740a51b332593cd7508829d27bade8516ec3618320b5fab687834e5986e94c7"
parts=[]
for i,size in enumerate(EXPECTED_PARTS,1):
    data=(ROOT/f"{STEM}.part{i:02d}").read_bytes()
    assert len(data)==size,(i,len(data),size)
    parts.append(data)
xz=b"".join(parts)
assert hashlib.sha256(xz).hexdigest()==EXPECTED_XZ_SHA
raw=lzma.decompress(xz)
assert hashlib.sha256(raw).hexdigest()==EXPECTED_GLB_SHA
magic,ver,declared=struct.unpack_from("<4sII",raw,0)
assert magic==b"glTF" and ver==2 and declared==len(raw)
json_size,json_type=struct.unpack_from("<II",raw,12)
assert json_type==0x4e4f534a
doc=json.loads(raw[20:20+json_size])
assert len(doc["meshes"])==11
assert len(doc["materials"])==6
triangles=sum(doc["accessors"][p["indices"]]["count"]//3 for m in doc["meshes"] for p in m["primitives"])
assert triangles==14192,(triangles,"unexpected geometry")
out=ROOT/"WuhanSnakeHill_EastRoad_SurfaceStudy_v4.glb"
out.write_bytes(raw)
print(json.dumps({"path":str(out),"glb_bytes":len(raw),"meshes":len(doc["meshes"]),"triangles":triangles,"sha256":EXPECTED_GLB_SHA},ensure_ascii=False))
