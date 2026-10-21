#!/usr/bin/env python3
"""Unpack and verify the original 2026-10-21 V4 road+terrain design study.
This V4 .xz was re-uploaded as one SHA-verified Git blob (not partial segments).
"""
from pathlib import Path
import lzma,hashlib,json,struct
ROOT=Path(__file__).resolve().parent
source=ROOT/"WuhanSnakeHill_EastRoad_SurfaceStudy_v4.glb.xz"
raw_xz=source.read_bytes()
assert len(raw_xz)==156516
assert hashlib.sha256(raw_xz).hexdigest()=="0c83a43766a34f353456f1acbefaf46963a7e39ac58c9433adaadd447e2e7683"
raw=lzma.decompress(raw_xz)
assert len(raw)==925000
assert hashlib.sha256(raw).hexdigest()=="7740a51b332593cd7508829d27bade8516ec3618320b5fab687834e5986e94c7"
magic,version,n=struct.unpack_from("<4sII",raw,0)
assert magic==b"glTF" and version==2 and n==len(raw)
jl,jt=struct.unpack_from("<II",raw,12)
assert jt==0x4e4f534a
j=json.loads(raw[20:20+jl])
assert len(j["meshes"])==11
assert len(j["materials"])==6
triangles=sum(j["accessors"][p["indices"]]["count"]//3 for m in j["meshes"] for p in m["primitives"])
assert triangles==14192,triangles
out=source.with_suffix("")
out.write_bytes(raw)
print(json.dumps({"file":str(out),"bytes":len(raw),"sha256":hashlib.sha256(raw).hexdigest(),"meshes":len(j["meshes"]),"triangles":triangles}))
