#!/usr/bin/env python3
"""Export 3 independently reimportable true glTF2 GLB terrain LODs from documented SRTM CSV.
Source DEM 30m effective resolution, 65x73 original archive bilinear upsamples; NOT an 8m survey.
No Unity used. World axes X East, Y relative elevation, Z South.
"""
from pathlib import Path
import struct, csv, math, hashlib, json, lzma, argparse
WEST,EAST,SOUTH,NORTH=114.2949,114.3003,30.5443,30.5497
ORIGLON,ORIGLAT=114.2976,30.5470
LOCAL_ZERO_M=40.0
NX,NY=65,73
def read_csv(path):
 with open(path,encoding='utf-8',newline='') as f:
  rows=[[int(v) for v in row] for row in csv.reader(l for l in f if not l.startswith('#'))]
 assert len(rows)==NY and all(len(row)==NX for row in rows)
 return rows
def p32(vs):return struct.pack('<%sf'%len(vs),*vs)
def align4(b):return b+b'\x00'*((-len(b))%4)
def make_glb(grid,step,path):
 rowids=list(range(0,NY,step))
 colids=list(range(0,NX,step))
 assert rowids[-1]==NY-1 and colids[-1]==NX-1
 width,height=len(colids),len(rowids)
 pos=[];heights=[]
 for j in rowids:
  lat=NORTH-j*(NORTH-SOUTH)/(NY-1)
  for i in colids:
   lon=WEST+i*(EAST-WEST)/(NX-1)
   h=grid[j][i]/100
   pos.append(((lon-ORIGLON)*96200, h-LOCAL_ZERO_M,-(lat-ORIGLAT)*110540))
   heights.append(h)
 indices=[]
 for j in range(height-1):
  for i in range(width-1):
   a=j*width+i;b=a+1;d=a+width;c=d+1
   indices.extend((a,c,b, a,d,c))  # counter-clockwise yields upward +Y
 normals=[[0.,0.,0.] for _ in pos]
 for f in range(0,len(indices),3):
  ia,ib,ic=indices[f:f+3]
  ax,ay,az=pos[ia]; bx,by,bz=pos[ib];cx,cy,cz=pos[ic]
  ux,uy,uz=bx-ax,by-ay,bz-az
  vx,vy,vz=cx-ax,cy-ay,cz-az
  cr=(uy*vz-uz*vy,uz*vx-ux*vz,ux*vy-uy*vx)
  for k in (ia,ib,ic):
   normals[k][0]+=cr[0];normals[k][1]+=cr[1];normals[k][2]+=cr[2]
 norms=[]
 for x,y,z in normals:
  s=math.sqrt(x*x+y*y+z*z)
  assert s>1e-12
  norms.extend((x/s,y/s,z/s))
 assert min(norms[1::3])>0.40, 'Terrain must face upward'
 color=bytearray()
 for h in heights:
  f=max(0.,min(1.,(h-29.)/45.))
  color.extend((int(67+22*f),int(102+33*f),int(61+15*f),255))
 flatpos=[c for p in pos for c in p]
 idxbuf=struct.pack('<%sH'%len(indices),*indices)
 chunks=[align4(p32(flatpos)),align4(p32(norms)),align4(bytes(color)),align4(idxbuf)]
 offsets=[];end=0
 for chunk in chunks:
  offsets.append(end);end+=len(chunk)
 boundslo=[min(p[i] for p in pos) for i in range(3)]
 boundshi=[max(p[i] for p in pos) for i in range(3)]
 gltf={
  'asset':{'version':'2.0','generator':'EnglishStrike GroundedWuhanTerrainExporter 1.0','extras':{'source':'AWS Mapzen SRTM-derived Terrain Tiles','vertical_datum':'EGM96 approximate, local zero=40m','native_source_resolution':'~30 metres, 65x73 is upsampled bilinear, not real 8m survey','srtm_acknowledgement':'SRTM terrain data courtesy of USGS / Mapzen Terrain Tiles'}},
  'scene':0,'scenes':[{'nodes':[0]}],
  'nodes':[{'name':'SRTM_Wuhan_SnakeHill_LOD'+str(step),'mesh':0,'extras':{'OSM_world_origin_lonlat':[ORIGLON,ORIGLAT],'LODstep':step}}],
  'meshes':[{'name':'SnakeHillTerrainOnly_LOD'+str(step),'primitives':[{'attributes':{'POSITION':0,'NORMAL':1,'COLOR_0':2},'indices':3,'material':0}]}],
  'materials':[{'name':'HeightDebugColor_NotSurveyedLandcover','pbrMetallicRoughness':{'baseColorFactor':[1,1,1,1],'metallicFactor':0,'roughnessFactor':.98},'doubleSided':False}],
  'buffers':[{'byteLength':end}],
  'bufferViews':[{'buffer':0,'byteOffset':offsets[k],'byteLength':len(chunks[k]),'target':34963 if k==3 else 34962} for k in range(4)],
  'accessors':[
   {'bufferView':0,'componentType':5126,'count':len(pos),'type':'VEC3','min':boundslo,'max':boundshi},
   {'bufferView':1,'componentType':5126,'count':len(pos),'type':'VEC3'},
   {'bufferView':2,'componentType':5121,'normalized':True,'count':len(pos),'type':'VEC4'},
   {'bufferView':3,'componentType':5123,'count':len(indices),'type':'SCALAR','min':[min(indices)],'max':[max(indices)]}]
 }
 jsonbytes=align4(json.dumps(gltf,separators=(',',':'),ensure_ascii=False).encode('utf-8').replace(b'\n',b' '))
 jsonbytes=jsonbytes.rstrip(b'\x00')+b' '*((-len(jsonbytes.rstrip(b'\x00')))%4)
 body=b''.join(chunks)
 filebytes=struct.pack('<4sII',b'glTF',2,12+8+len(jsonbytes)+8+len(body))+struct.pack('<I4s',len(jsonbytes),b'JSON')+jsonbytes+struct.pack('<I4s',len(body),b'BIN\x00')+body
 path.write_bytes(filebytes)
 comp=lzma.compress(filebytes,preset=9|lzma.PRESET_EXTREME)
 gzpath=Path(str(path)+'.xz');gzpath.write_bytes(comp)
 # Reparse headers, ensure geometry indices correct on disk.
 raw=gzpath.read_bytes();un=lzma.decompress(raw)
 assert un==filebytes and len(filebytes)==struct.unpack_from('<I',filebytes,8)[0]
 parsed=json.loads(filebytes[20:20+len(jsonbytes)].decode('utf-8').strip())
 assert parsed['meshes'][0]['primitives'][0]['indices']==3
 return {'level':step,'glb_bytes':len(filebytes),'glb_sha256':hashlib.sha256(filebytes).hexdigest(),'compressed_bytes':len(raw),'xz_sha256':hashlib.sha256(raw).hexdigest(),'num_vertices':len(pos),'num_triangles':len(indices)//3,'grid':[width,height],'positive_y_normals':min(norms[1::3])>0.4,'bounds':{'min':boundslo,'max':boundshi},'output':str(gzpath)}
def main():
 p=argparse.ArgumentParser();p.add_argument('--csv',required=True);p.add_argument('--out',required=True);a=p.parse_args()
 grid=read_csv(a.csv);out=Path(a.out);out.mkdir(parents=True,exist_ok=True)
 report=[make_glb(grid,k,out/('Wuhan_SnakeHill_TerrainOnly_LOD%d.glb'%({1:0,2:1,4:2}[k]))) for k in (1,2,4)]
 (out/'LODs_Validation.json').write_text(json.dumps({'LOD_reports':report,'license':'Mapzen Terrain Tiles; SRTM courtesy USGS, see official terrain registry','real_elev_m_approximate':[min(min(x) for x in grid)/100,max(max(x) for x in grid)/100]},indent=2))
 print(json.dumps(report,indent=2))
if __name__=='__main__':main()

