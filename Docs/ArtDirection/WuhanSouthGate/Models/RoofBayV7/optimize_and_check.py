#!/usr/bin/env python3
"""Pack existing RoofBayV7 GLB for art handoff; retain all geometry, UV and materials.
Lossy JPEG re-encodes non-color photographic normal/roughness maps at high quality
to avoid uploading large lossless png. This is a study artifact, not mobile perf-tested.
"""
from pathlib import Path
from io import BytesIO
import sys,struct,json,hashlib,lzma
from PIL import Image
def glb_repack(src):
    raw=src.read_bytes()
    magic,version,declared=struct.unpack_from("<4sII",raw,0)
    assert magic==b"glTF" and version==2 and declared==len(raw)
    jl,jtype=struct.unpack_from("<II",raw,12)
    assert jtype==0x4e4f534a
    j=json.loads(raw[20:20+jl])
    p=20+jl
    bl,btype=struct.unpack_from("<II",raw,p)
    assert btype==0x004e4942
    payload=raw[p+8:p+8+bl]
    imgviews={}
    for x in j['images']:
        i=x['bufferView']
        assert i not in imgviews
        imgviews[i]=x
    out=bytearray()
    for k,v in enumerate(j['bufferViews']):
        original=payload[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']]
        if k in imgviews and imgviews[k]['mimeType']=='image/png':
            im=Image.open(BytesIO(original)).convert('RGB')
            b=BytesIO()
            im.save(b,'JPEG',quality=88,optimize=True,subsampling=0)
            original=b.getvalue()
            imgviews[k]['mimeType']='image/jpeg'
        while len(out)%4:out.append(0)
        v['byteOffset']=len(out)
        v['byteLength']=len(original)
        out.extend(original)
    while len(out)%4:out.append(0)
    j['buffers'][0]['byteLength']=len(out)
    body=json.dumps(j,separators=(',',':'),ensure_ascii=False).encode('utf-8')
    while len(body)%4:body+=b' '
    compact=struct.pack('<4sII',b'glTF',2,28+len(body)+len(out))
    compact+=struct.pack('<II',len(body),0x4e4f534a)+body
    compact+=struct.pack('<II',len(out),0x004e4942)+out
    assert len(compact)==struct.unpack_from("<I",compact,8)[0]
    assert all(im['mimeType']=='image/jpeg' for im in j['images'])
    assert len(j['images'])==18 and len(j['materials'])==6
    assert all(all(a in p['attributes'] for a in ('NORMAL','POSITION','TEXCOORD_0')) for m in j['meshes'] for p in m['primitives'])
    triangles=sum(j['accessors'][p['indices']]['count']//3 for m in j['meshes'] for p in m['primitives'])
    return compact,triangles,j
def main():
    directory=Path(sys.argv[1] if len(sys.argv)>1 else '/home/user/es_roofv7')
    report=[]
    for lod in (0,1,2):
        orig=directory/f'Huanghelou_RoofBayV7_LOD{lod}_PBR.glb'
        compact,tris,doc=glb_repack(orig)
        target=directory/f'Huanghelou_RoofBayV7_LOD{lod}_PhotoDerived_Optimized.glb'
        target.write_bytes(compact)
        packed=lzma.compress(compact,preset=9)
        xz=target.with_suffix(target.suffix+'.xz')
        xz.write_bytes(packed)
        check,_tri,_doc=glb_repack(target)
        assert check==compact and tris==_tri
        report.append({'lod':lod,'file':target.name,'bytes':len(compact),'sha256':hashlib.sha256(compact).hexdigest(),'xzbytes':len(packed),'xzsha256':hashlib.sha256(packed).hexdigest(),'triangles':tris,'meshes':len(doc['meshes']),'materials':len(doc['materials']),'embedded_photographic_source_derived_maps':len(doc['images']),'unity_editor_checked':False})
    (directory/'V7_optimized_report.json').write_text(json.dumps(report,indent=2))
    print(json.dumps(report))
if __name__=='__main__':main()
