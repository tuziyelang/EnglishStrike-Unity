#!/usr/bin/env python3
"""English Strike V6 study, original modular Huanghelou roof/eaves.
Generated geometry/texture are authored approximations, NOT photogrammetry.
Build 3 GLB LODs in glTF Y-up metres, no Unity or Cloud Build.
"""
import math,struct,json,hashlib,os
from pathlib import Path
from io import BytesIO
import numpy as np
from PIL import Image
R=Path('/home/user/es_roofv6');R.mkdir(exist_ok=True)
rng=np.random.default_rng(20261021)
MATERIALS={}
def tex(name,rgb,rough):
 n=256
 noise=rng.random((32,32));h=np.asarray(Image.fromarray(np.uint8(noise*255)).resize((n,n),Image.Resampling.BICUBIC),dtype=float)/255-.5
 fine=rng.random((n,n))-.5
 h=h*.75+fine*.25
 base=np.clip(np.array(rgb)[None,None,:]*(1+.38*h[:,:,None]),0,255).astype('uint8')
 mr=np.zeros((n,n,3),dtype='uint8');mr[:,:,0]=255;mr[:,:,1]=np.uint8(np.clip((rough+.09*h)*255,2,255))
 dx=np.roll(h,-1,axis=1)-np.roll(h,1,axis=1);dy=np.roll(h,-1,axis=0)-np.roll(h,1,axis=0)
 nn=np.stack([-.13*dx,-.13*dy,np.ones_like(dx)],axis=2);nn/=np.linalg.norm(nn,axis=2)[:,:,None]
 nor=np.uint8(np.clip((nn*.5+.5)*255,0,255))
 MATERIALS[name]=tuple(Image.fromarray(x,'RGB') for x in (base,mr,nor))
for name,rgb,rough in [('glaze',[180,117,38],.28),('ridge',[131,82,30],.37),('timber',[66,40,26],.76),('lacquer',[120,31,24],.38),('bracket',[41,100,86],.53),('shade',[26,22,18],.90)]:
 tex(name,rgb,rough)
class Batch:
 def __init__(self):self.v=[];self.f=[];self.uv=[]
 def add(self,v,f,uv=None):
  i=len(self.v);self.v+=list(v);self.f += [tuple(i+j for j in face) for face in f];self.uv+=list(uv if uv is not None else [(0,0)]*len(v))
 def box(self,x,y,z,a,b,c):
  corners=np.array([[x-a/2,y-b/2,z-c/2],[x+a/2,y-b/2,z-c/2],[x+a/2,y+b/2,z-c/2],[x-a/2,y+b/2,z-c/2],[x-a/2,y-b/2,z+c/2],[x+a/2,y-b/2,z+c/2],[x+a/2,y+b/2,z+c/2],[x-a/2,y+b/2,z+c/2]])
  faces=[(0,1,2),(0,2,3),(4,6,5),(4,7,6),(0,5,1),(0,4,5),(1,6,2),(1,5,6),(2,7,3),(2,6,7),(3,4,0),(3,7,4)]
  self.add(corners,faces,[(0,0),(.5,0),(.5,.5),(0,.5)]*2)
 def rod(self,points,r=.08,side=8):
  p=np.array(points,float);v=[];f=[];uv=[]
  for i,c in enumerate(p):
   d=p[min(i+1,len(p)-1)]-p[max(0,i-1)]
   d/=max(1e-10,np.linalg.norm(d))
   aa=np.cross(d,[0,0,1])
   if np.linalg.norm(aa)<.01:aa=np.cross(d,[0,1,0])
   aa/=np.linalg.norm(aa);bb=np.cross(d,aa)
   for k in range(side):
    t=2*math.pi*k/side;v.append(c+r*(math.cos(t)*aa+math.sin(t)*bb));uv.append((k/side,i*.07))
  for i in range(len(p)-1):
   for j in range(side):
    a=i*side+j;b=i*side+(j+1)%side;f.extend([(a,b,b+side),(a,b+side,a+side)])
  self.add(v,f,uv)
def height(x,y):
 return 4.65+3.25*(y/6.3)**1.53+1.05*(abs(x)/7.5)**8*(1-y/6.3)**3
def material_images(doc,B):
 for name,ims in MATERIALS.items():
  ids=[]
  for im,mime in zip(ims,('image/jpeg','image/png','image/png')):
   bio=BytesIO();im.save(bio,'JPEG' if mime=='image/jpeg' else 'PNG',quality=84)
   while len(B)%4:B.append(0)
   off=len(B);data=bio.getvalue();B.extend(data)
   view=len(doc['bufferViews']);doc['bufferViews'].append({'buffer':0,'byteOffset':off,'byteLength':len(data)})
   image=len(doc['images']);doc['images'].append({'bufferView':view,'mimeType':mime})
   tid=len(doc['textures']);doc['textures'].append({'source':image,'sampler':0});ids.append(tid)
  doc['materials'].append({'name':name,'doubleSided':True,'pbrMetallicRoughness':{'baseColorTexture':{'index':ids[0]},'metallicRoughnessTexture':{'index':ids[1]},'roughnessFactor':1,'metallicFactor':1},'normalTexture':{'index':ids[2],'scale':.26}})
def glb(parts):
 doc={'asset':{'version':'2.0','generator':'EnglishStrike RoofBay V6'},'scene':0,'scenes':[{'nodes':[]}],'nodes':[],'meshes':[],'materials':[],'textures':[],'images':[],'samplers':[{'magFilter':9729,'minFilter':9987,'wrapS':10497,'wrapT':10497}],'accessors':[],'bufferViews':[],'buffers':[{'byteLength':0}]}
 buf=bytearray();material_images(doc,buf);keys=list(MATERIALS)
 def addbuf(raw,target=None):
  while len(buf)%4:buf.append(0)
  off=len(buf);buf.extend(raw);o={'buffer':0,'byteOffset':off,'byteLength':len(raw)}
  if target:o['target']=target
  idx=len(doc['bufferViews']);doc['bufferViews'].append(o);return idx
 def acc(a,ty,component,target=None,bounds=False):
  a=np.ascontiguousarray(a);idx=addbuf(a.tobytes(),target);o={'bufferView':idx,'componentType':component,'count':len(a),'type':ty}
  if bounds:o['min']=a.min(axis=0).tolist();o['max']=a.max(axis=0).tolist()
  idx=len(doc['accessors']);doc['accessors'].append(o);return idx
 for name,b in parts.items():
  if not b.f:continue
  pos=np.asarray(b.v,dtype=np.float32)
  # Convert authoring Z-up to glTF Y-up, front is +Z.
  pos=pos[:,[0,2,1]].copy();pos[:,2]*=-1
  faces=np.asarray(b.f,dtype=np.uint32)
  norms=np.zeros_like(pos)
  vv=np.cross(pos[faces[:,1]]-pos[faces[:,0]],pos[faces[:,2]]-pos[faces[:,0]])
  for i in range(3):np.add.at(norms,faces[:,i],vv)
  lens=np.linalg.norm(norms,axis=1);norms=norms/np.maximum(lens[:,None],1e-8)
  t=acc(pos,'VEC3',5126,34962,True);n=acc(norms,'VEC3',5126,34962);u=acc(np.asarray(b.uv,dtype=np.float32),'VEC2',5126,34962)
  ix=np.ascontiguousarray(faces.reshape(-1).astype(np.uint16 if len(pos)<65535 else np.uint32))
  inds=acc(ix,'SCALAR',5123 if ix.dtype==np.uint16 else 5125,34963)
  mi=len(doc['meshes']);doc['meshes'].append({'name':'RoofBayV6_'+name,'primitives':[{'attributes':{'POSITION':t,'NORMAL':n,'TEXCOORD_0':u},'indices':inds,'material':keys.index(name)}]})
  doc['nodes'].append({'name':'RoofBayV6_'+name,'mesh':mi});doc['scenes'][0]['nodes'].append(len(doc['nodes'])-1)
 while len(buf)%4:buf.append(0)
 doc['buffers'][0]['byteLength']=len(buf);src=json.dumps(doc,separators=(',',':')).encode()
 while len(src)%4:src+=b' '
 return struct.pack('<4sII',b'glTF',2,28+len(src)+len(buf))+struct.pack('<II',len(src),0x4e4f534a)+src+struct.pack('<II',len(buf),0x004e4942)+buf
report=[]
for lod in (0,1,2):
 B={name:Batch() for name in MATERIALS}
 # ceramic skin + overlapping custom molded barrel tiles
 v=[];uv=[];f=[];nx=50 if lod<2 else 18;ny=20 if lod<2 else 8
 for iy in range(ny+1):
  y=6.3*iy/ny
  for ix in range(nx+1):
   x=-7.5+15*ix/nx;v.append((x,y,height(x,y)-.07));uv.append((x*.24,y*.24))
 for iy in range(ny):
  for ix in range(nx):
   q=iy*(nx+1)+ix;f.extend([(q,q+1,q+nx+2),(q,q+nx+2,q+nx+1)])
 B['shade'].add(v,f,uv)
 if lod==0:
  for col in range(37):
   cx=-7.2+col*.40
   for row in range(19):
    y0=.02+row*.335;v=[];uv=[];f=[]
    for iy in range(3):
     y=y0+iy*.19
     for ix in range(7):
      u=ix/6;x=cx+(u-.5)*.38
      z=height(x,min(6.3,y))+.015+.09*math.sin(math.pi*u)+.028*(1-iy/2)
      v.append((x,min(6.3,y),z));uv.append((x*.31,y*.31))
    for iy in range(2):
     for ix in range(6):
      a=iy*7+ix;f.extend([(a,a+1,a+8),(a,a+8,a+7)])
    B['glaze'].add(v,f,uv)
 else:
  v=[];uv=[];f=[];nx=36 if lod==1 else 16;ny=18 if lod==1 else 9
  for iy in range(ny+1):
   y=iy*6.3/ny
   for ix in range(nx+1):
    x=-7.5+ix*15/nx;v.append((x,y,height(x,y)+.04));uv.append((x*.35,y*.35))
  for iy in range(ny):
   for ix in range(nx):
    a=iy*(nx+1)+ix;f.extend([(a,a+1,a+nx+2),(a,a+nx+2,a+nx+1)])
  B['glaze'].add(v,f,uv)
 for i in range(38 if lod==0 else (18 if lod==1 else 9)):
  x=-7.3+i*14.6/((37 if lod==0 else (17 if lod==1 else 8)))
  B['ridge'].rod([(x,j*6.3/20,height(x,j*6.3/20)+.09) for j in range(21)],.048 if lod==0 else .08,6)
 B['ridge'].rod([(x,-.12,height(x,0)-.08) for x in np.linspace(-7.5,7.5,55)],.12,8)
 B['timber'].rod([(x,-.15,height(x,0)-.26) for x in np.linspace(-7.5,7.5,55)],.16,8)
 for x in (-7.46,7.46):B['ridge'].rod([(x,j*6.3/20,height(x,j*6.3/20)+.15) for j in range(21)],.12,8)
 for i in range(7 if lod==0 else 5):
  x=-6.3+i*(2.1 if lod==0 else 3.15);z=4.15+.2*(abs(x)/7.5)**8
  B['timber'].box(x,1.1,z-.55,.44,1.3,.26)
  B['bracket'].box(x,1.07,z-.74,1.55,.63,.25)
  B['bracket'].box(x,1.07,z-.97,.94,1.04,.23)
  B['timber'].box(x,1.03,z-1.20,.45,1.25,.28)
 B['lacquer'].box(0,1.1,2.52,14.5,.53,.51)
 B['timber'].box(0,1.1,2.04,14.5,.45,.26)
 for x in (-6.3,-2.1,2.1,6.3):
  # vertical columns
  B['lacquer'].box(x,1.1,1.14,.42,.42,2.3)
  B['timber'].box(x,1.1,.02,.59,.57,.22)
 if lod==0:
  for i in range(37):
   x=-7.3+i*.4;B['ridge'].rod([(x-.09,-.20,height(x,0)-.04),(x,-.24,height(x,0)+.015),(x+.09,-.20,height(x,0)-.04)],.035,7)
 output=glb(B);p=R/('Huanghelou_RoofBayV6_LOD%d_PBR.glb'%lod);p.write_bytes(output)
 triangles=sum(len(k.f) for k in B.values())
 report.append({'file':p.name,'bytes':len(output),'sha256':hashlib.sha256(output).hexdigest(),'triangles':triangles,'PBR_materials':len(MATERIALS),'embedded_textures':len(MATERIALS)*3,'actual_Unity':False})
(R/'build_report.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))
