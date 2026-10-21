#!/usr/bin/env python3
"""Reassemble the real verified CC0 PBR road module from nine Git binary blobs.
This does NOT install into Unity; the first-person art stage remains unapproved.
"""
from pathlib import Path
import hashlib,lzma,json,struct
ROOT=Path(__file__).resolve().parent
STEM="Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1.glb.xz"
SIZES=[120000]*8+[60088]
GIT_SHA1=["5d5c05e682cf1569f57e3fb5955392882680534e","80ba1c5ae18ffed79ba42a4225592f17659cbefa","9430ed5e12fe0e844e173a0b580459d4e871bc22","934bd6bf25e732c218432c3cce13f3ec2a50eac4","0223e13ac84167391d356e7293e5ec947f41f057","6caa3681ee860f906422eceb258e8546670e7500","4a3e9c1bab540120bc8e6b6ddff454d1e59b6f17","caf41b433b518818e6cfab87f7fa280aabe57c53","5eb6b635c7823fa3c9ee1325a74e8be4282d11f1"]
SHA_XZ="1d780a52747f420669c0b5cea1770c8ba70c90281f7b834f267190a1318eeb86"
SHA_GLB="7234f416dbe0164828f6325a3d43c67757f55ca2389ab7e5c107a4e58379a67f"
parts=[]
for i,(size,gh) in enumerate(zip(SIZES,GIT_SHA1),1):
    p=ROOT/(STEM+f".part{i:02d}")
    raw=p.read_bytes()
    assert len(raw)==size,(str(p),len(raw),size)
    gitblob=hashlib.sha1(b"blob "+str(len(raw)).encode("ascii")+bytes([0])+raw).hexdigest()
    assert gitblob==gh,(i,gitblob,gh)
    parts.append(raw)
xz=b"".join(parts)
assert len(xz)==1020088
assert hashlib.sha256(xz).hexdigest()==SHA_XZ
glb=lzma.decompress(xz)
assert len(glb)==2190852
assert hashlib.sha256(glb).hexdigest()==SHA_GLB
magic,v,n=struct.unpack_from("<4sII",glb,0)
assert magic==b"glTF" and v==2 and n==len(glb)
js_len,js_typ=struct.unpack_from("<II",glb,12)
assert js_typ==0x4e4f534a
doc=json.loads(glb[20:20+js_len])
assert len(doc["meshes"])==12
assert len(doc["materials"])==4
assert len(doc["images"])==6
assert len(doc["textures"])==6
assert len(doc["nodes"])==12
assert all("TEXCOORD_0" in pr["attributes"] for mesh in doc["meshes"] for pr in mesh["primitives"])
triangles=sum(doc["accessors"][pr["indices"]]["count"]//3 for mesh in doc["meshes"] for pr in mesh["primitives"])
assert triangles==6448,triangles
out=ROOT/"Wuhan_EastRoad_PhotoPBR_SurfaceModule_v1.glb"
out.write_bytes(glb)
print(json.dumps({"path":str(out),"bytes":len(glb),"SHA256":SHA_GLB,
   "independent_nodes":12,"triangles":6448,
   "embedded_CC0_images":6,"tested_in_Unity":False},ensure_ascii=False))
