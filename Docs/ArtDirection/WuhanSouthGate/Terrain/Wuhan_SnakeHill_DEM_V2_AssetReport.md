# Wuhan Snake Hill Terrain V2 — Real SRTM-backed 3D model

2026-10-20: This is an actual **Blender-created GLB terrain scene**, using the 65 × 73 georeferenced DEM excerpt already recorded in this repository. **Not** a finished Wuhan city, an approved scenic vista, or a tested Unity scene.

## Actual model binary
- `Wuhan_SnakeHill_DEM_V2_65x73.glb.xz` — XZ compressed **149,796 bytes**, SHA256 `77694b231f02809f882949bdda35a192d8aba4c5c97084ce94b7a326de8de7c0`.
- Restored `Wuhan_SnakeHill_DEM_V2_65x73.glb` — **903,992 bytes**, SHA256 `3e56b986435a22ff53f002eb2303f7cc5b6d6f9489fcefa0be033f3070afb2f8`.
- Programmatic binary GLB2 parser check passed: magic `glTF`, header length matches payload, 10 meshes, 14,184 triangles across all study-scene objects, 5 materials, 12 scene nodes; 0 animation.
- Actual Blender source revision 2: https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3 .
- Blender source scripts in `Source/build_snakehill_dem_blender.py` then `Source/upgrade_snakehill_dem_v2_65x73.py`. The source of truth for heights is `Wuhan_SnakeHill_65x73_HeightCM.csv`, not embedded V1 coarser grid.
- Blender inspection confirmed **4,745 terrain vertices / 4,608 quads (9,216 terrain triangles)** plus visual-only road markers and two landmark position markers. The exported total triangle count is higher because it contains those markers and text meshes.

## Geography and vertical datum
- WGS84 bounding box lon 114.2949–114.3003, lat 30.5443–30.5497 (approximately 518×597m).
- X East / horizontal Z South in Unity as existing `GeoConverter.cs`; Blender uses X east / Y south / Z up. Set orientation/vertical datum correctly when importing.
- Approx elevation from **full** 65×73 grid: tower centroid `61.70m` EGM96-ish, south-gate centroid `44.40m`, East Road endpoints `43.84m` (E) and `44.71m` (W). These are terrain radar samples **not surveyed exact ground elevations**.
- Source public Mapzen Terrain Tiles / SRTM and data caveats documented at `../README.md`. The output 65×73 grid is **bilinear resampling**; it does not represent a surveyed 8m grid or accurate local stairs, embankments, or curbs.
- Notice the earlier V1 coarse 17×19 terrain study approximated tower 60.69m and gate 45.59m; V2 corrects the model to the full numerical dataset.

## Reproduce / unpack
From repository root:

```sh
python3 - <<'PY'
from pathlib import Path
import lzma,hashlib
p=Path('Docs/ArtDirection/WuhanSouthGate/Terrain/Wuhan_SnakeHill_DEM_V2_65x73.glb.xz')
assert hashlib.sha256(p.read_bytes()).hexdigest() == '77694b231f02809f882949bdda35a192d8aba4c5c97084ce94b7a326de8de7c0'
data=lzma.decompress(p.read_bytes())
assert hashlib.sha256(data).hexdigest() == '3e56b986435a22ff53f002eb2303f7cc5b6d6f9489fcefa0be033f3070afb2f8'
out=p.with_suffix('')
out.write_bytes(data)
print(out, len(data))
PY
```

## Quality and engineering gates
- Model GLB also contains editor reference poles, text labels, and cyan **OSM centerline marker**. These are **visual annotations**, not finished road terrain, not Yellow Crane Tower architecture. Remove or hide them for a game prefab.
- This is **broad relief**, no real photo-matched tower, south-gate courtyards, buildings, tree species, retaining walls, calibrated roadway, or Unity visual result. Do not substitute Blender aerial height study for actual FPS street-level proof.
- Before game use: clear reference props, strip research materials, accurately relocate the tower and south gate, verify scale/rotations, generate colliders/navmesh, integrate permitted environmental assets, inspect representative ground-height control points, optimize URP shaders/LODs and Android framerate. No Cloud build or main merge authorized.
- Codex/Muse are paused from additional user-directed work until the user wants Unity integration. This model archiving itself requires no new tasks from either agent.
