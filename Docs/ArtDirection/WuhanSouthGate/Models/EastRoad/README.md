# Snake Hill + Huanghelou East Road surface study V4 (2026-10-21)

**Actual GLB bytes are committed here in 3 verified chunks**, with the complete rebuild script and original Blender 5.2 modeling source at `../Source/huanghelou_eastroad_dem_surface_study_v2.py`.

## What is and is NOT delivered
- Original SRTM/Mapzen **65×73** heightfield on the existing Blender 3D Jutsu [project revision 4](https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3), **not a newly surveyed terrain**.
- OSM way **105570787**, road-centerline trace **86.88 m**, unchanged source vertex locations, combined in a GLB with terrain.
- Real editable 3D: separate asphalt ribbon, two physically modeled kerbs, two footpaths, staggered paving slabs, 3 ring-and-grid drainage inserts, first-person eye-level camera and a working sun light. Polygon count includes both old terrain and new candidate street parts.
- The road width **6.8 m**, 1.8 m walkway widths, kerb heights, drain positions and surface materials are *artist assumptions*, NOT confirmed site measurements. Do not build gameplay collisions from these without review.
- Procedural bump/noise shader in Blender is **not included faithfully in GLB**; glTF exported only basic material values, and this is NOT a photoreal built-up streetscape. The existing 5 sets of CC0 PBR surface photographs from sibling Materials folders remain the intended texture sources for future URP work.
- Not a finished Huanghelou or Snake Hill game level; no street facades, real site vegetation, slope surveying, Unity renderer, Cloud Build or Android verification. Existing rejected Huanghelou V4 model is unchanged.

## Independent binary validation
```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/EastRoad/unpack_and_validate.py
```
The three GitHub blobs concatenate to **156,516 bytes**, XZ SHA256 `0c83a43766a34f353456f1acbefaf46963a7e39ac58c9433adaadd447e2e7683`; unpack to **925,000 bytes**, GLB SHA256 `7740a51b332593cd7508829d27bade8516ec3618320b5fab687834e5986e94c7`. glTF header/declared length passed; **11 meshes, 6 exported materials, 14,192 triangles** in the delivered scene.
Actual Blender revision 4 mesh generation and glTF export both succeeded. **Visual quality / Unity integration unapproved** pending inspected real render and editor screenshots. Render source is explicitly Blender, never presented as Unity output.

## Later integration notes
Keep the existing `WuhanSample` and `main` branch untouched. Use only this as a **non-production study asset**. Coordinates of original study (before glTF axis conversion): Blender X east / Y south / Z up, OSM GIS origin lon 114.2976 lat 30.5470; terrain elevation uses nominal 40 m zero. Verify the importer's handedness and material textures independently, do not subtract the height zero twice. The road study is in a different map area from WuhanSample's existing 300×300 m boundary. The user must authorize Unity/Codex later, no cloud execution requested.

**Sources and rights**: © OpenStreetMap contributors — ODbL (way 105570787); terrain SRTM courtesy USGS/Mapzen, see existing Terrain metadata. Blender-generated added roadway meshes are newly authored procedural study geometry.
