# Huanghelou East Road / Snake Hill — V4 study archive
The existing SRTM Snake Hill heightfield is preserved as the base; the original OSM way 105570787 centerline (86.88m) was used to construct assumed asphalt road, sidewalks, kerbs and drainage. **Neither road width/grade nor site furniture placement has been ground surveyed.**
The genuine archive `WuhanSnakeHill_EastRoad_SurfaceStudy_v4.glb.xz` is a single SHA-verified binary GitHub blob (156,516 bytes). Unpack with:
```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/EastRoad/unpack_and_validate.py
```
The resulting GLB: 925,000 bytes, SHA256 `7740a51b332593cd7508829d27bade8516ec3618320b5fab687834e5986e94c7`, glTF v2, 11 mesh objects, 6 material slots and 14,192 triangles. Compressed SHA256: `0c83a43766a34f353456f1acbefaf46963a7e39ac58c9433adaadd447e2e7683`.

**Correction, 2026-10-21:** An earlier three-part upload was actually truncated by a transport tool even though GitHub commits returned success. The truncated parts were deleted and the exact original compressed bytes re-submitted to GitHub as a single Git blob, verified against the expected Git blob SHA1 `9ed5feb1d6d862d3c0f61e886d29743d77c2808e`. The earlier split reconstruction instructions are invalid.

The V4 scene was **visually rejected** after the first-person Blender Workbench preview revealed severe unphysical road surface/terrain issues. The subsequent V5 geometry/grade study also failed photorealism due to toy-ball canopy and no photographic materials; see `../../VISUAL_AUDIT_20261021.md`. Use this V4 as a technical/provenance archive, not as final or Unity-integrated art.

Updated derivative actual photographic PBR surface module, if present, is separately tracked with explicit quality limitations. The existing Blender scene project is https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3 . No Unity, build, HUD or APK test has been run. Source: © OSM contributors (ODbL), terrain USGS/Mapzen.
