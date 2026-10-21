#!/usr/bin/env python3
"""V6 -> V7 documented study patch: physically modeled tile roof and CC0 photographic microtexture.
Repro input: sibling ../RoofBayV6/roofbay_v6_build.py, original ambientCG
RoofingTiles005_1K-JPG.zip + Wood039_1K-JPG.zip, download URLs in README.
Output: 3 LOD GLBs, glTF 2.0, never engine-tested or photo-surveyed.
"""
from pathlib import Path
import os,sys
src=Path(sys.argv[1] if len(sys.argv)>1 else "/home/user/roof_v6_repo.py")
v6=src.read_text(encoding='utf-8')
assert "RoofBay V6" in v6 and "def tex(name,rgb,rough):" in v6
v7=v6.replace("English Strike V6 study","English Strike V7 study").replace("RoofBay V6","RoofBay V7").replace("RoofBayV6","RoofBayV7").replace("es_roofv6","es_roofv7")
start=v7.index("def tex(name,rgb,rough):")
end=v7.index("for name,rgb,rough in [",start)
new_tex=r'''# CC0 photographic source material: ambientCG RoofingTiles005 and Wood039.
# Photographs are color-transformed; NOT a scan of glazed Yellow Crane Tower tiles.
import zipfile
def tex(name,rgb,rough):
    n=512
    srcasset="RoofingTiles005" if name in ("glaze","ridge","shade") else "Wood039"
    archive=Path("/home/user")/(srcasset+".zip")
    if not archive.exists():raise FileNotFoundError("CC0 texture pack required: "+str(archive))
    with zipfile.ZipFile(archive) as z:
        def get(part):
            with z.open(srcasset+"_1K-JPG_"+part+".jpg") as f:
                return Image.open(BytesIO(f.read())).convert("RGB").resize((n,n),Image.Resampling.LANCZOS)
        photo=np.asarray(get("Color"),dtype=float)/255.
        roughphoto=np.asarray(get("Roughness").convert('L'),dtype=float)/255.
        normal=np.asarray(get("NormalGL"),dtype=np.uint8)
    brightness=.30*photo[:,:,0]+.58*photo[:,:,1]+.12*photo[:,:,2]
    # Preserve photographed micro-surface luminance and grain but clamp plastic saturation.
    contrast=np.clip(.82+(brightness-.48)*.72,.62,1.16)
    base=np.clip(np.asarray(rgb,dtype=float)[None,None,:]*contrast[:,:,None],0,255).astype("uint8")
    roughout=np.clip(rough*.72+roughphoto*.28,.08,.92)
    mr=np.zeros((n,n,3),dtype='uint8')
    mr[:,:,0]=255
    mr[:,:,1]=np.uint8(roughout*255)
    # channel B=0 metallic, weathering remains dielectric ceramic/wood.
    MATERIALS[name]=(Image.fromarray(base,"RGB"),Image.fromarray(mr,"RGB"),Image.fromarray(normal,"RGB"))
'''
v7=v7[:start]+new_tex+v7[end:]
start=v7.index("def height(x,y):")
end=v7.index("def material_images",start)
v7=v7[:start]+'''def height(x,y):
 # Corrected roof: nonlinear longitudinal slope and stronger lifted eave corners.
 yy=max(0,min(6.3,y))/6.3
 wing=(abs(x)/7.5)**9
 return 4.52+3.35*(yy**1.43) + 1.57*wing*(1-yy)**3.4 + .065*(1-yy)*math.cos(x*.65)
'''+v7[end:]
# add a roof-specific rafter module as continuous 3D wood elements placed below the ceramic skin
pos=v7.index(" for i in range(38 if lod==0 else")
rafters=''' # Authentic-looking curved exposed rafters, tracking underside of the same roof.
 for i in range(25 if lod==0 else (13 if lod==1 else 7)):
  x=-7.15+14.3*i/(24 if lod==0 else (12 if lod==1 else 6))
  p=[]
  for j in range(13):
   y=-.23+6.30*j/12
   p.append((x,y,height(x,max(0,y))-.31))
  B['timber'].rod(p,.095 if lod==0 else .13,7)
 # Long dark backing beam avoids visual gaps between disconnected small brackets.
 B['timber'].box(0,1.25,3.80,14.0,.66,.38)
'''
v7=v7[:pos]+rafters+v7[pos:]
a=v7.index(" for i in range(7 if lod==0 else 5):")
b=v7.index(" B['lacquer'].box(0,1.1,2.52",a)
new_brackets=''' # Structural reference: stacked bracket blocks tied by bent longitudinal beams.
 for i in range(9 if lod==0 else (7 if lod==1 else 5)):
  nx=8 if lod==0 else (6 if lod==1 else 4)
  x=-6.30+i*12.6/nx
  bottom=3.45+.24*(abs(x)/7.5)**9
  B['timber'].box(x,1.22,bottom-.18,.58,.78,.47)
  B['bracket'].box(x,1.20,bottom+.19,1.30,.88,.18)
  B['timber'].box(x,1.18,bottom+.43,.69,.76,.25)
  B['bracket'].box(x,1.19,bottom+.69,1.92,.58,.19)
  B['timber'].box(x,1.21,bottom+.84,.48,1.20,.23)
  B['ridge'].rod([(x-.80,1.18,bottom+.53),(x,1.18,bottom+.93),(x+.80,1.18,bottom+.53)],.075,7)
'''
v7=v7[:a]+new_brackets+v7[b:]
# initial tiles: reduce matte bar geometry to more natural overlapping rounded shell with row-by-row perturbation
old="z=height(x,min(6.3,y))+.015+.09*math.sin(math.pi*u)+.028*(1-iy/2)"
new="z=height(x,min(6.3,y))+.012+.125*math.sin(math.pi*u)+.046*(1-iy/2)+.004*math.sin(row*.75+col*.30)"
assert old in v7
v7=v7.replace(old,new)
# replace roof ridge excessive row rods, when shell individual tiles already produce grooves:
v7=v7.replace("38 if lod==0 else (18 if lod==1 else 9)","18 if lod==0 else (12 if lod==1 else 7)").replace("(37 if lod==0 else (17 if lod==1 else 8))","(17 if lod==0 else (11 if lod==1 else 6))")
# photometric base material no metal in original spec
v7=v7.replace("'metallicFactor':1}","'metallicFactor':0}")
assert "RoofBayV7" in v7 and "RoofingTiles005" in v7 and "for i in range(25 if lod==0" in v7
output=Path("/home/user/roof_v7_materialized.py")
output.write_text(v7,encoding='utf-8')
print("V7_SOURCE_CREATED",output,"chars",len(v7))
if __name__=="__main__" and os.environ.get("ES_V7_BUILD")=="1":
    exec(compile(v7,str(output),"exec"),{"__name__":"__main__"})
