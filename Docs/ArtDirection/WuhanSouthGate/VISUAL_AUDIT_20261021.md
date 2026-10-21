# Wuhan East Road V4 → V5 — actual Blender first-person visual FAIL (2026-10-21)

## Source control and actual runs
- Starting point: existing `feature/art-direction-catalog-20261019` assets; Snake Hill terrain in existing 3D Jutsu project revision **3**, **NOT recreated from zero**.
- V4 geometry revision **4**: existing DEM + OSM way 105570787, 86.88m traced road, kerbs, footpaths, paving and cast-iron grates. Real glTF 2.0 **925,000 bytes / 11 meshes / 6 GLB material slots / 14,192 indexed triangles**; verified binary compressed in `Models/EastRoad/`. Generated using `Models/Source/huanghelou_eastroad_dem_surface_study_v2.py`.
- V5 study revision **5**: preserving original heightfield, artists' assumed linear grade between DEM-derived road endpoints, two strip-style slope joins, example foliage locations; stored source `Models/Source/huanghelou_eastroad_dem_seamfix_v5.py`. **No V5 3D binary accepted for final assets.**
- Real `BLENDER_WORKBENCH` 640×360 V4 first-person preview was inspected: big dark void/ramp, floating lateral edges, non-photoreal environment. Rejected.
- Attached **real Blender workbench render from V5** (`WuhanEastRoad_V5_NOT_APPROVED_Workbench.jpg`, downscaled for review): slope/edge shape is more continuous, but barren terrain, spheres instead of real tree crowns, empty background, and flat/dark road remain obvious. **Rejected**. This image is a real render, NOT an AI concept, NOT a Unity screenshot.
- First Eevee rendering attempt interrupted by remote coordinator, so **photometric/color/texture and realistic lighting quality not validated**.

## Explicit quality gate failure
- V5 trees look like toy balls, exactly the wrong aesthetic for a high-quality photorealistic Wuhan FPS. Reject as final visual art; use vegetation only as placement/LOD test dummies.
- Road and hill have no real photographic PBR color/normal/roughness in the actual renderer/export. Blender procedural noise does not survive GLB reliably. Existing compliant ambientCG CC0 packages must be properly integrated and reviewed at 1.7m eye height.
- Site width, roadside landscaping, roadside utilities, stair locations and building elevations unmeasured. No verified south gate facade or tower in camera; terrain is 30m native DEM and cannot prove exact curb height.
- Do **not** transfer V5 to Unity/Codex/Muse as visually approved content, do not mark art complete, do not alter main or trigger Unity Cloud.

## Next actually-needed visual work
1. Legally sourced / independently verifiable detailed Huanghelou exterior, including photos from front + 45 degrees; reject generic stacked roofs and expensive but poor model V4.
2. Apply checked CC0 Asphalt033/Concrete048/Ground106/Rock051/Bricks097 photo textures and verify URP normal channel and roughness inversion, UV metres, and near-camera repetition.
3. Acquire or author realistic trees with leaf geometry, branch architecture and material variations (not simple spheres), no unverified site placement claims.
4. Site photographs/site plans for the exact 87m street, south gate steps, slope, retaining wall and buildings; keep 6.8m driving width as a *design assumption* until measured.
5. Engine gate remains actual Unity FPS viewpoints and Android FPS/memory check by later user-approved integration.

## Sources
OpenStreetMap way 105570787: © OpenStreetMap contributors, ODbL. Terrain: Mapzen/SRTM/USGS, SRTM native ~30m. Existing terrain and PBR files, source and licenses retained in adjacent project folders. No third-party Yellow Crane Tower model has been imported or licensed in this change.
