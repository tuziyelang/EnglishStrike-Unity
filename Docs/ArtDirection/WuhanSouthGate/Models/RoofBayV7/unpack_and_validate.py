#!/usr/bin/env python3
"""Validate and reconstruct English Strike Huanghelou V7 LOD0/1/2 GLBs.
All checks are local and use only Python stdlib. Does not run Unity.
"""
import hashlib,json,struct,lzma
from pathlib import Path
ROOT=Path(__file__).resolve().parent
REPORT=[{"lod":0,"sha":["0eed889d5f111fd70b9d37e21e3229c191eaaa52","66415f2e7dd2a8d8d6c412a5fec5fec6db95976a","6b2a23ad85295b116e87196accd4a10e17f6d39c","973f62333961d4061ff81cd64407cb9b8d9208b5","3680eb53bb442b1789a0d6ea80d103c7ad545b4a","4e94a50ec08ab4cf1c5c833afd7e5f93d4486794"],"xzbytes":966416,"xzsha":"7c211e50f2be50dc53a76d9d4b99b81246700dfe8f17821bbc8e18aabffad798","glbbytes":2126844,"glbsha":"dbc2b4589b15ca25062e392cfffedc1fb7e72fc5637eeb11b3ff98c2ce618a52","tri":31720},{"lod":1,"sha":["ab878480e67f108020fedeed9e07cecbc3668ff7","35ff076986d01a9528cbaed84834faad434c9ffe","e0164b374c4cf0a2c6f51993086a77cd2bbaa157","ee1cbb469bcb776e683ee97965d29ebc72828b5d","0db17897968f24bb0b67ecc33b5b2a8263952ca7"],"xzbytes":751356,"xzsha":"38b5963feb9d48fdbe7e5c5e208cf9560a571517fe19ccb7b94e039bcff001f6","glbbytes":1467496,"glbsha":"1393cd19e643724b50bd516618fdc0197a6f35ea1b58e7ddf43131c5b85ffbef","tri":11476},{"lod":2,"sha":["b7f0d41b229ac3ca58ad1ff7fb1dcbc530beb869","cf0a2cccf11653b50913235ff681981f177586b5","63b5ddc9c2a71de3b4522008b56bdd7f4ac35998","7b54de484a2c5f32d518164203176af6a7a1cfcb"],"xzbytes":719100,"xzsha":"ad247b4f6f9b60c47f7b3d2cde80347ef1da9e613726f348e301101daa02b7a2","glbbytes":1349464,"glbsha":"9803ad2dee8d796a500323650d1314e2dd0ade9eaf163dfc1dba9ddd5967fa7e","tri":6372}]
def main():
 for d in REPORT:
  name=f'Huanghelou_RoofBayV7_LOD{d["lod"]}_PhotoDerived_Optimized.glb'
  stem=name+".xz"
  rawparts=[]
  for i,expected in enumerate(d['sha'],1):
   path=ROOT/(stem+f'.part{i:02d}')
   raw=path.read_bytes()
   expectedsize=180000 if i<len(d['sha']) else d['xzbytes']-(i-1)*180000
   assert len(raw)==expectedsize,(path,len(raw),expectedsize)
   objsha=hashlib.sha1(b'blob '+str(len(raw)).encode()+bytes([0])+raw).hexdigest()
   assert objsha==expected,(path,objsha)
   rawparts.append(raw)
  xz=b''.join(rawparts)
  assert len(xz)==d['xzbytes'] and hashlib.sha256(xz).hexdigest()==d['xzsha']
  glb=lzma.decompress(xz)
  assert len(glb)==d['glbbytes'] and hashlib.sha256(glb).hexdigest()==d['glbsha']
  magic,v,L=struct.unpack_from('<4sII',glb,0)
  assert magic==b'glTF' and v==2 and L==len(glb)
  n,tag=struct.unpack_from('<II',glb,12)
  assert tag==0x4e4f534a
  j=json.loads(glb[20:20+n])
  assert len(j['images'])==18 and len(j['meshes'])==6 and len(j['materials'])==6
  assert all(q['mimeType']=='image/jpeg' for q in j['images'])
  assert all(all(k in p['attributes'] for k in ['POSITION','NORMAL','TEXCOORD_0']) for mesh in j['meshes'] for p in mesh['primitives'])
  tris=sum(j['accessors'][p['indices']]['count']//3 for mesh in j['meshes'] for p in mesh['primitives'])
  assert tris==d['tri'],(tris,d['tri'])
  (ROOT/name).write_bytes(glb)
  print(json.dumps({'LOD':d['lod'],'bytes':len(glb),'triangles':tris,'images':18,'hash_ok':True,'unity_tested':False,'file':name},ensure_ascii=False))
if __name__=="__main__":main()
