# English Strike Wuhan art — photo-verified V2 failure and surface assets (2026-10-20)

**User-approved overall target:** Wuhan urban realism in an FPS, not a full game styled like the temporary G-03 robot or simplified paper/folded roofs.

## Proof, not promises

1. `Huanghelou_RealPhoto_vs_V2_VisualAudit.jpg`: **left is actual real building from CC0 photo, right is actual Blender V2 render**. The building's tier and roof silhouette **visibly do not match**. The real structure has deep intersecting winged eaves, a complex top and sharply distinguishable rooftop gables and ornamental timber. V2 stacks smooth radial roofs with regular strip columns. Both sources visible side by side; do not call V2 finished.
2. `WuhanEastRoad_V1_NOT_APPROVED_FPSEye.jpg`: real Blender first-person render of independent [road-study source](Models/Source/wuhan_eastroad_streetlookdev_v1.py). This is **only** an 86.88 m authentic OSM road centerline plus artist-hypothesized sidewalks/trees/lamps in a blank world. It has no credible surrounding site, hills, building elevations, photographed storefronts or landmarks. **Not an acceptable Wuhan game environment or Unity screenshot**.
3. `Materials/WuhanStreet_CC0_2xMobilePBR_v1.zip`: real photogrammetry-derived **6 texture maps** (~149 KB) for asphalt and concrete, including each albedo, tangent normal and roughness (512×512). Git blob verified. Licensed **CC0** by ambientCG. This is a tangible step toward better surface realism, not an already imported Unity material. See [Materials/README.md](Materials/README.md).

## Main photographic source

Left-hand photo **“Yellow Crane Tower, Wuhan (10160289433).jpg”**, original photographer **Gary Lee Todd**, via Wikimedia Commons `https://commons.wikimedia.org/wiki/File:Yellow_Crane_Tower,_Wuhan_(10160289433).jpg`. Source metadata lists **CC0** (public-domain dedication); comparison board was made from a resized thumbnail and visually labeled. This does **not** make all Huanghelou photos CC0. No source photographer attribution mandatory for CC0, but we credit author anyway.

Building architect **中南建筑设计院 (2015)** `https://csadi.com.cn/xmzs/dbzp/whhz_2094/201505/t20150508_52086.html`: 1985 revival, 51.4 m, five outward tiers, “四望如一，层层飞檐”、“下隆上锐，其状如筒”; red columns, ornate glazed roof/ridgework. 2026 city archives coverage documents 72 columns and 60 upturned eave corners: `https://www.wuhan.gov.cn/zjwh/whrw/202608/t20260826_2838750.shtml`.

Another freely listed external *candidate*, **not acquired nor imported**: CUNO photogrammetry “黄鹤楼 Yellow Crane Tower” on Sketchfab (CC Attribution, 177.5k triangles) `https://sketchfab.com/3d-models/yellow-crane-tower-8d56b5d7f23246be91da35b7a33328fe`. Photogrammetry may improve resemblance but needs creator attribution, a licensed download and game-ready LOD/cleanup; do not falsely claim it is in repo. No paid purchase authorized.

## Actual next art change

- Source evidence and shape first: calibrate relative eaves/corner/gable silhouette against **multiple legally sourced photographs** and proper elevation/OSM position. Reject roof-tier stacking and invented south gate frontage. Both the OSM gate vs third-party map labels and local DEM need independent verification.
- For street visual realism: photography or licensed PBR for curb, stone, old retaining walls, trees/vegetation, appropriate urban scenery; photo-matched spatial positioning and slope. The source road `way 105570787` preserves correct line geometry, but width 7m and sidewalk/street furniture are *visual assumptions*.
- Use `Materials/README.md` for actual CC0 PBR maps and correct URP smoothness conversion.
- For future asset quality: pass at least two photographic viewpoints, separate material lookdev, LOD and draw-call budget, verified scale/placement, and then actual Unity 6000.3.22f1 visual evidence. No code merge/build or additional work requested from Codex/Muse in this stage.

**Status:** Reference-photo mismatch documented; 3D street material pack acquired and stored; no finished Wuhan scene, no approved Huanghelou model, no Unity scene, no Android APK.
