# Wuhan Snake Hill DEM — clean game terrain V3 (true GLB; 2026-10-20)

**This is verified real 3D terrain geometry, NOT a finished city scene, architecture, materials, road network or Unity build.**

## Deliverable
- `Wuhan_SnakeHill_TerrainOnly_V3.glb.xz`: XZ-compressed glTF Binary 2.0 `.glb`. **117,224 bytes** (compressed SHA256 `59b9fceada49dfcf5aa347f8fc9ee1346ab01d621e45de94bdb6b6abee2010bb`). Uncompressed `.glb` **685,992 bytes** (SHA256 `66da783709aac9ee52ebaf08beab1328feee065a1de86b22e87daedfb201ce91`).
- True geometry: **one** terrain mesh, **4,745 vertices**, **9,216 triangle faces**, 1 material. No OSM road tubes, lighthouse-like tower/gate location beacons, or other placeholder geometry in exported meshes. Two authoring-scene nodes may remain for camera/light, but no additional mesh geometry.
- 518 x 597m extent; local coordinates **X east, Y south, Z relative height**, centered around longitude **114.2976**, latitude **30.5470**, using **40.0m EGM96-ish** reference height.
- Source full `65×73` bilinear-resampled Mapzen/SRTM (native source ~30m) grid is stored in this folder under `Wuhan_SnakeHill_65x73_HeightCM.csv`, 16-bit PNG and `Wuhan_SnakeHill_DEM_Metadata.json`. Note: denser resampling **does not** improve ~30m native relief accuracy.
- V1/V2 Blender source: `Source/build_snakehill_dem_blender.py` (original source-grid geometry), `Source/upgrade_snakehill_dem_v2_65x73.py` (full numerical grid replacement); `Source/isolate_snakehill_terrain_v3.py` (remove reference annotation geometry).
- Inspect original [Blender model](https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3) **revision 3**. Revision 2 retains the annotation demo.

## Binary proof
Downloaded and independently parsed exact GLB bytes: magic `glTF`, glTF version `2`, declared header length = 685,992, 1 mesh with indexed triangles = 9,216, 1 material, zero embedded animations. V3 differs from study export V2, which carried 10 meshes including markers.

## Extract & check without any AI tools
```python
from pathlib import Path
import lzma, hashlib
src=Path('Docs/ArtDirection/WuhanSouthGate/Terrain/Wuhan_SnakeHill_TerrainOnly_V3.glb.xz')
assert hashlib.sha256(src.read_bytes()).hexdigest() == '59b9fceada49dfcf5aa347f8fc9ee1346ab01d621e45de94bdb6b6abee2010bb'
raw=lzma.decompress(src.read_bytes())
assert hashlib.sha256(raw).hexdigest() == '66da783709aac9ee52ebaf08beab1328feee065a1de86b22e87daedfb201ce91'
dst=src.with_suffix('')
dst.write_bytes(raw)
print(dst, len(raw))
```

## Known limits before Unity import
- Native DEM grid approx **30m** accuracy; not usable for curb, footpath, stair or precise building plinth heights without real survey/photo reference. Terrain contains possible radar/vegetation/urban returns; geographic vertical control remains approximate.
- Blender Z-up and Y-south conversion to Unity X-east, Z-south, Y-up must be checked by a known coordinate anchor. Do not apply same 40m reference subtraction twice.
- The material is a diagnostic terrain color and **NOT** photoreal foliage or actual local land use. No verified vegetation/retaining walls/real street facades.
- To ship it, use an approved GLB importer or convert externally, align with original OSM 2D footprints, create flat/graded walkable paths with non-destructive terrain edits, real shrubs/trees and photo evidence, LOD and collision. None performed.
- **Do not trigger Cloud Build or merge**. User requests art prepared before Codex/Muse resume. Test and real Unity screenshots are reserved for a later approved engineering stage.

## Credits
SRTM terrain data courtesy USGS / Mapzen Terrain Tiles: [AWS Terrain Tiles](https://registry.opendata.aws/terrain-tiles/). Existing OSM geo data remains © OpenStreetMap contributors under ODbL.
