# Huanghelou Roof Bay V7 — photo-derived PBR, geometry-study deliverables

**2026-10-21. Candidate art, not an accepted photoreal Yellow Crane Tower / Unity scene.**

## Why this exists
Continue rather than overwrite the real V6 `../RoofBayV6/` source and binary history. The original user-approved three AI reference views set only artistic *lighting and mood*. The real licensed close-up from [Gary Lee Todd, Wikimedia Commons CC0](../RealPhotoGuide/README.md) remains the building form guide. Wuhan government publishes 51.4m tower height, 30m bottom width, 18m top width; **this independent roof bay is not a surveyed subset of that building**, and cannot be stacked blindly into a five-storey model.

## Actual V7 changes from V6
- Rebuilt roof scalar curve with stronger upturned eave ends and corrected longitudinal slope.
- Separate curved timber rafters track roof underside; restrained interleaved support brackets replace visibly floating rectangular layers.
- Ceramic color, roughness and normal textures **photography-derived** from [ambientCG RoofingTiles005](https://ambientcg.com/a/RoofingTiles005), [Wood039](https://ambientcg.com/a/Wood039), both CC0. Roof gold and column red were **artistically color-transformed**, not photos of Yellow Crane Tower itself, and tile repetition is still visible.
- Embedded portable GLB texturing, six semantic meshes, six PBR materials, 18 image slots. Image and roughness/normal channels JPEG packed to reduce unneeded transfer bloat; on Unity URP, tangent reconstruction/smoothness packing and filtering need actual checks.

## Delivered real binaries and tests
All 3 LOD GLB files were generated using `upgrade_v6_to_v7.py` followed by `optimize_and_check.py`. **15 binary XZ segment blobs** are stored with exact Git-object SHA-1 checks of the original compressed data. Each is at most 180,000 bytes; rebuilding does not require a Git LFS account or user forwarding archives:

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV7/unpack_and_validate.py
```

| Asset | Triangles | GLB size | License/format validation |
|---|---:|---:|---|
| LOD0: close range | 31,720 | 2,126,844 bytes | glTF2, 6 meshes, 6 materials, 18 texture maps, checksum |
| LOD1: mid range | 11,476 | 1,467,496 bytes | same |
| LOD2: far range | 6,372 | 1,349,464 bytes | same |

The script verifies *every* Git SHA-1 object and complete compressed GLB SHA-256 before writing each finished GLB; it also checks glTF headers, indexed triangle counts, normals and UV0.

**Real render evidence**: `RoofBayV7_LOD0_ActualThreeJS_20261021.jpg` is an actual Chromium Three.js GLTFLoader WebGL output from the optimized LOD0 bytes (1152×768), *not* AI image, Unity, or phone screenshot. GLB loaded without JavaScript errors, six GLB meshes were present. JPEG SHA-256: `edd993303050ac0a12add0365715c22e5e805fa68c8dd5ff8129b787564d6693`.

## Acceptance and safety
- **Pass:** source license, 3 GLBs with reconstructable/integrity-checked bytes, actual browser WebGL load, camera render of LOD0.
- **Fail:** photo-faithful Yellow Crane Tower exterior, custom structural dougong geometry, repeated roof tile pattern, site-integrated Sheshan terrain, full-building cinematic texture/light quality. Looks like a detailed modular roof element, not a finished photoreal monument.
- **Not tested:** Unity 6.3 URP rendering/import, glTF tangents, PBR mask smoothness conversion, Android device FPS/memory, collisions, a playable level. Neither Unity Cloud nor the Unity repo's gameplay assets were modified.
- Source scripts depend on Python 3 with NumPy/Pillow and the official CC0 1K-JPG material ZIP archives and V6 sibling source. Prebuilt GLBs do not require ZIP downloads. They are **not source photography scans**. Do not misrepresent them as such.
- Keep `main` intact, PR #8 draft, Muse/Codex paused. Do not merge without visual acceptance.

**Suggested quality gate next:** true C-shaped eave cross-section, non-repetitive corner ornaments, believable painted dougong interlocking bracket topology, gold glazed tile photographic wear calibrated to documentary macro photos; then produce 1.7-m FPS eye-level shot matching real Wuhan site before acceptance.
