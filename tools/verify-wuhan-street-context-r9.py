#!/usr/bin/env python3
"""Offline verify and optionally prepare real Wuhan Street R9 OBJ/MTL/PNG.
Python 3.10+ stdlib only. Original ArtSource files are never overwritten.
Usage: python tools/verify-wuhan-street-context-r9.py [--prepare]
"""
from __future__ import annotations
import argparse, base64, hashlib, json, shutil, struct
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/"Assets/EnglishStrike/ArtSource/WuhanArchitecture/StreetContextR9"
OUT=ROOT/"Assets/EnglishStrike/Generated/WuhanStreetContextR9Native"
EXPECTED={"L":(39,980),"R":(29,764),"ROAD":(34,1016)}
MAPS={x:"ES_R8_"+x+"_Albedo256.png" for x in ("Asphalt","LimePlaster","OldBrick","Concrete","RoofSlate")}
MAPS={"ES_R8_"+k:v for k,v in MAPS.items()}

def objcheck(path,mtl,groups_expected,faces_expected):
    material_names={l.split(maxsplit=1)[1].strip() for l in mtl.read_text().splitlines() if l.startswith("newmtl ")}
    verts=[];uv=normals=faces=0;groups=set();used=set()
    lines=path.read_text().splitlines()
    assert any(l=="mtllib "+mtl.name for l in lines[:8]),"MTL link mismatch"
    for line in lines:
        p=line.split()
        if not p:continue
        if p[0]=="v":verts.append(tuple(map(float,p[1:4])))
        elif p[0]=="vt":uv+=1
        elif p[0]=="vn":normals+=1
        elif p[0]=="g":groups.add(" ".join(p[1:]))
        elif p[0]=="usemtl":used.add(p[1])
        elif p[0]=="f":
            assert len(p)==4,"non-triangle face"
            idx=[]
            for tok in p[1:]:
                a=tok.split("/")
                assert len(a)==3 and all(x.isdigit() for x in a)
                v,t,n=map(int,a)
                assert 1<=v<=len(verts) and 1<=t<=uv and 1<=n<=normals
                idx.append(v-1)
            assert len(set(idx))==3
            a,b,c=[verts[i] for i in idx]
            ab=[b[i]-a[i] for i in range(3)];ac=[c[i]-a[i] for i in range(3)]
            cross=[ab[1]*ac[2]-ab[2]*ac[1],ab[2]*ac[0]-ab[0]*ac[2],ab[0]*ac[1]-ab[1]*ac[0]]
            assert sum(x*x for x in cross)>1e-15,"zero-area triangle"
            faces+=1
    assert len(groups)==groups_expected,(len(groups),groups_expected)
    assert faces==faces_expected,(faces,faces_expected)
    assert verts and uv and normals and used and used<=material_names
    return {"groups":len(groups),"triangles":faces,"vertices":len(verts),"uv":uv,"normals":normals}

def textures():
    manifest=json.loads((SRC/"Textures/texture_manifest.json").read_text())
    assert len(manifest["files"])==5
    decoded={}
    for f in manifest["files"]:
        path=ROOT/f["encoded"]
        assert path.parent==SRC/"Textures"
        data=base64.b64decode(path.read_text().strip(),validate=True)
        assert len(data)==f["size"] and hashlib.sha256(data).hexdigest()==f["sha256"]
        assert data[:8]==b"\x89PNG\r\n\x1a\n" and struct.unpack(">II",data[16:24])==(256,256)
        name=Path(f["output"]).name
        assert name in MAPS.values()
        decoded[name]=data
    assert len(decoded)==5
    return decoded

def mtl_with_maps(text):
    out=[];active=None
    for line in text.splitlines():
        if line.startswith("newmtl "):
            if active in MAPS:out.append("map_Kd Textures/"+MAPS[active])
            active=line[7:].strip()
        out.append(line)
    if active in MAPS:out.append("map_Kd Textures/"+MAPS[active])
    return "\n".join(out)+"\n"

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument("--prepare",action="store_true")
    args=ap.parse_args()
    stats={}
    for part,(groups,faces) in EXPECTED.items():
        stem="ES_Wuhan_R9_"+part
        stats[part]=objcheck(SRC/(stem+".obj"),SRC/(stem+".mtl"),groups,faces)
    images=textures()
    assert sum(x["triangles"] for x in stats.values())==2760
    if args.prepare:
        (OUT/"Textures").mkdir(parents=True,exist_ok=True)
        for part in EXPECTED:
            stem="ES_Wuhan_R9_"+part
            shutil.copy2(SRC/(stem+".obj"),OUT/(stem+".obj"))
            (OUT/(stem+".mtl")).write_text(mtl_with_maps((SRC/(stem+".mtl")).read_text()))
        for name,data in images.items():
            path=OUT/"Textures"/name
            assert not path.exists() or path.read_bytes()==data,"Generated texture conflict"
            path.write_bytes(data)
    print(json.dumps({"status":"PASS","quality":"NOT_APPROVED","triangles":2760,
                      "obj":stats,"png_verified":len(images),"prepared":args.prepare}))
if __name__=="__main__":main()
