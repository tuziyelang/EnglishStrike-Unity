# ES-AR01 3D Weapon Prototype V1

Actual GLB multi-mesh original prototype modeled to match the approved ES-AR01 visual direction (ceramic white armor, graphite mechanical frame, blue energy strips, sight, magazine, stock).

## Files
- `ES_AR01_SciFi_Rifle_HardSurface_Prototype_v1.glb` — true 3D GLB asset, 86,220 bytes; SHA256 `a09d001902968b0e7a22ecc484d265d652b380793da5b4aa2dc054db888ca485`
- `ES_AR01_Model_Rendered_Preview.png` — camera-projected preview of real GLB triangles, not source concept art
- `Source/build_es_ar01.py` — editable Python/Trimesh procedural source (requires trimesh, numpy, shapely)

## Actual validation
- GLB output exports and reimports with `trimesh.load(...,force="scene")`: 115 separate meshes / 3,056 triangles / eight PBR material categories.
- Mesh world bounds x=-0.597..0.5415 m, y=-0.0915..0.0915 m, z=0.7095..1.338 m; overall length about 1.14 m.
- Coordinate system from authoring source is Z-up; barrel points toward -X. Exporter/importer axis conversion must be checked. Place pivot/muzzle and first-person hand positions **in Unity after scale/orientation verification**.
- Original approved art under `Docs/ArtDirection/Originals/`, including ES-AR01 side and three-quarter design references.

## Not completed
- This is a visual/procedural prototype, not the approved photo-real production mesh. It remains stylized/low-poly with coarse edges vs concept art.
- Not rigged/animated, no recoil, reload or hand animations; no Unity scene/prefab imported, compiled or tested.
- No Cloud Build quota spent, no main merge or runtime changes.
- glTF/GLB import requires a verified Unity importer (e.g. glTFast) or conversion; don't assume .glb is natively importable.
- Review before shipping on Android: silhouette/fidelity, triangle budgets, collider, shader emission, actual frame rate.
