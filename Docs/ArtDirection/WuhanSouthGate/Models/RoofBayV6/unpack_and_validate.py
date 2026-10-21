#!/usr/bin/env python3
"""Reassemble exact GitHub binary blobs into English Strike RoofBayV6 LOD GLBs.
Uses Python standard library. Verifies each original Git SHA1 and SHA256 of final GLB.
"""
from pathlib import Path
import hashlib, json, struct, lzma
HERE=Path(__file__).resolve().parent
DATA=[{"lod":0,"parts":["1e4c3f994709bee270ac48ccfb2cac798aac492f","2375763d2fd18b9df07b4d32ae684863a151f73e","cd49c15ef153b5b1e88872a4790d1144a22449c1","825b0c79721ba7d7b0c26505a82b17aada4752a3","921813b79228b3fbfcf485ecba4e4d236e06725a","f4baac4dab976b6c7fec4beb3659e21f8f7c0554"],"size":943136,"glb_bytes":1655724,"glbsha":"3546575cee066b1078e8d03b60d5477e7993caa6825c46d32aea39817ba98f52","xzsha":"8a74143aeb78d128c6ba8ae4d47884b50768653a6197e5a248a9476ec2ff091a","tris":31852},{"lod":1,"parts":["2d9fb88fcb0a642986de2fd8e19ecacadfd75c1d","27bc59ed933b328c9d1b9b47011dfa79448a81c7","bf7922d595cb16ff6a04a1664f1dc2d9708de2f7","42863eaf9398d1eb283d1dd0a0b9705dfdce5ae1","de88803473cdd16975fd70bdb96c5464d280eaf1"],"size":782684,"glb_bytes":969116,"glbsha":"6c6f1e25e55e59adf039f8b05b053c90cbc4c38b551aa9caf6028b47c7940a0d","xzsha":"df8187ae9e3e0997d25c5afa2278ddecbb710947e28f087dc43e9eece5d19937","tris":10344},{"lod":2,"parts":["abf9502c78134ac1bf803f00c8d4a094a1cae899","b6f73471522ea92ec3ca0a375fc77ca663e007fc","80f42c4a36ba36b104cb0fd918f4f65aa14cf22e","e10362430c2d4dce2299d5ea90e43590deefefbd","5eed7c500417227fd7a5f75d0831c9b6da9c52c2"],"size":757284,"glb_bytes":857684,"glbsha":"5469da61e091b74d7c7478f2cc0b99b55bbcf12da404e53c0173122675251879","xzsha":"8a86ebfc7c9c220c36ed7862dade964905e4be5ea430fd1f04840f0e1badd6af","tris":5464}]
def check(lod):
    chunks=[]
    for i,sha in enumerate(lod['parts']):
        f=HERE/(f"Huanghelou_RoofBayV6_LOD{lod['lod']}_PBR.glb.xz.part{i+1:02d}")
        b=f.read_bytes()
        expected_size=180000 if i<len(lod['parts'])-1 else lod['size']-180000*(len(lod['parts'])-1)
        assert len(b)==expected_size,(f,len(b))
        gitsha=hashlib.sha1(b"blob "+str(len(b)).encode()+bytes([0])+b).hexdigest()
        assert gitsha==sha,(f,gitsha,sha)
        chunks.append(b)
    compressed=b"".join(chunks)
    assert len(compressed)==lod['size']
    assert hashlib.sha256(compressed).hexdigest()==lod['xzsha']
    glb=lzma.decompress(compressed)
    assert len(glb)==lod['glb_bytes']
    assert hashlib.sha256(glb).hexdigest()==lod['glbsha']
    magic,version,length=struct.unpack_from('<4sII',glb,0)
    assert magic==b'glTF' and version==2 and length==len(glb)
    n,jtag=struct.unpack_from('<II',glb,12)
    assert jtag==0x4e4f534a
    doc=json.loads(glb[20:20+n])
    assert len(doc['materials'])==6 and len(doc['images'])==18
    assert len(doc['meshes'])==6 and len(doc['textures'])==18
    tris=0
    for mesh in doc['meshes']:
        for p in mesh['primitives']:
            assert all(key in p['attributes'] for key in ('POSITION','NORMAL','TEXCOORD_0'))
            tris+=doc['accessors'][p['indices']]['count']//3
    assert tris==lod['tris'],(tris,lod['tris'])
    out=HERE/(f"Huanghelou_RoofBayV6_LOD{lod['lod']}_PBR.glb")
    out.write_bytes(glb)
    return {"output":str(out),"sha256":lod['glbsha'],"triangles":tris,"meshes":6,"PBR_images":18,"unity_tested":False}
if __name__=="__main__":
    for d in DATA: print(json.dumps(check(d),ensure_ascii=False))
