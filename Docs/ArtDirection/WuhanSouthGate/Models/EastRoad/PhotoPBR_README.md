# English Strike — Wuhan East Road real-photo PBR road surface asset v1
**2026-10-21, verifiable 3D file / NOT a visually accepted game scene.**

## What is actually inside

The newest **independent glTF 2.0 GLB road module**, based on the original Snake Hill / OSM work; no main gameplay code, animator, enemy or Unity scene is changed. There are **12 separate renderable 3D meshes, 6,448 indexed triangles, 4 materials, six embedded photographic JPEG maps** (Color, tangent NormalGL, metallic/roughness packed G channel for asphalt and concrete), and a UV0 set for every render primitive. Road centerline follows OSM way **105570787**, nominal trace 86.88 metres. Surfaces are textured on approximate *metre-scale repeat UVs* rather than a giant flat image: asphalt repeat ~3.4m; concrete ~1.25–1.65m. The module contains the road, paving slabs, sidewalks, kerbs, embankment side strips and drains **but deliberately EXCLUDES** the visually rejected ball-canopy trees and original DEM mesh.

Source photos: ambientCG **Asphalt033** https://ambientcg.com/a/Asphalt033 and **Concrete048** https://ambientcg.com/a/Concrete048 , source 1K-JPG packs. These are ambientCG **CC0** photographic materials, see https://docs.ambientcg.com/license . Each derivative map is 768×768 JPEG, preserving independent normal and packed roughness for Unity URP texture workflows. Existing other Ground106/Rock051/Bricks097 CC0 source derivatives elsewhere in the art branch remain unchanged.

**The 9 binary parts are real raw compressed bytes, not text/base64 files.** Each was transmitted with 12KB lossless chunks over the connector, and its final Git blob SHA1 was matched against the original file's git-object hash; the previous V4 truncated-transfer failure was fixed separately and is not repeated here. Reassemble and validate:

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/EastRoad/unpack_photopbr_and_validate.py
```

The 9 parts, 8×120,000 + 60,088 = **1,020,088 bytes compressed**, XZ SHA256 `1d780a52747f420669c0b5cea1770c8ba70c90281f7b834f267190a1318eeb86`. Final GLB: **2,190,852 bytes**, SHA256 `7234f416dbe0164828f6325a3d43c67757f55ca2389ab7e5c107a4e58379a67f`. All Git blob SHA1s, glTF length, actual geometry counts, embedded map count and UV0 attributes are validated by the script.

Build/reproduce converter: `pack_cc0_photo_pbr_surface_v1.py`, requires Pillow and the original `Asphalt033.zip` / `Concrete048.zip` CC0 photo packs plus the intermediate V5 Blender export. The GLB here is already self-contained and **does not require installing those ZIP archives**, which are not redistributed to save space.

## Explicit limitations (no marketing exaggeration)
1. The **GLB format/integrity** passed checks; **no Unity 6.3 import, no Android/URP rendering, no FPS, no touch/HUD/English gameplay tests** took place.
2. Not a final photoreal scene: lacks checked real streetside facades, actual Yellow Crane Tower building, lifelike trees, convincing dusk/moist pavement/sky/shadows and camera-matched real site photos. A technical V5 Workbench street render elsewhere on this branch was explicitly **rejected**.
3. The approximate road 6.8m width, 1.8m sidewalks, curb height, embankment and grade are **artistic construction assumptions**, not surveyed or attributable to OSM. Native terrain raster was SRTM ~30m and cannot resolve curb/stair geometry.
4. URP normal map handedness and smoothness packing must be verified before material use; glTF supplies roughness in G whereas URP Lit standard mask workflows may require repacking / smoothness inversion. No tangents exported: importer may need to generate mesh tangents for normal mapping.
5. The model has coordinates aligned with existing GIS base (+X east, glTF Y up, -Z south) rather than recentered player-world origin; imported model placement, visibility/occlusion and collision need review separately. No Cloud Build initiated.

Legal: © OpenStreetMap contributors, ODbL applies to original traced roadway. SRTM courtesy USGS/Mapzen applies to existing terrain-only asset (not embedded here). ambientCG original photos and derived maps CC0. Added original mesh layout authored for this project.

This is **a genuine improvement of source data quality**, not a claim that the English Strike game already looks like the target Wuhan street photo.
