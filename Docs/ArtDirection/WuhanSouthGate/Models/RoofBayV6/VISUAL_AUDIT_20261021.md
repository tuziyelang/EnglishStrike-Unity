# V6 Roof Bay — verified rendering and acceptance report (2026-10-21)

## Source and actual model geometry
Original procedural single roof-bay candidate (not a photo-captured model), created by this repository's `roofbay_v6_build.py` and committed into PR #8 as 16 binary LZMA chunks for 3 full GLB LODs. Reassembly `unpack_and_validate.py` was **actually executed successfully** for each LOD (glTF 2.0 header, SHA-256, 6 meshes, 6 PBR materials, 18 embedded images, normals, UV0, indices / triangle counts). Each Git blob SHA-1 was independently checked during transport, and the final remote Git tree was inspected to show correct sizes and SHA-1 IDs.

LOD0 31,852 triangles; LOD1 10,344; LOD2 5,464.

## Actual visual render evidence

`RoofBayV6_REAL_WebGL.jpg` is a **real screenshot** from loading the exact `Huanghelou_RoofBayV6_LOD0_PBR.glb` created with this generator into **Three.js GLTFLoader**, rendered in headless Chromium at 1152×768. Console: `ready=true`, `error=''`, 6 mesh objects. File SHA-256 `94a0645befdb40772fdaebd74ae904bebe1b3a22cdc0a435b65a9c03229646f5`. This screenshot is **not AI-generated and not from Unity or a phone**.

The screenshot demonstrates a recognizable upward-tapered, slightly curled golden roof surface with tile ribs and timber/green bracket supports. However these are **approximate modeled components** with original *procedural* 256px PBR surfaces. The roof is still too uniformly repetitive and bright/golden, bracket organization is only conceptual, wood scale looks schematic, and true building photo comparison is missing. **Final photoreal quality gate NOT PASSED**.

## What this DOES NOT establish

- Not a faithful measured excerpt of the actual 1985 rebuilt Wuhan Yellow Crane Tower. AI concept images from current chat are mood reference only; CC0 Gary Lee Todd real photo provides a shape target but this roof bay has not been calibrated to it.
- Not an entire tower, complete Snake Hill, entrance, environment, or playable scene. No actual 2-angle building photographic match, weathered gold tile photography, correctly calculated bracket spacing, or accurate base-to-hill position.
- No URP import test, no direct Unity lighting, no Android FPS/memory test, no use in `Assets/` or game scene, no APK, **NO Unity Cloud trigger**.
- No Codex or Muse actions or changes to stable `main`. The user has asked that development continue only on this art branch, with PR #8 remaining Draft.
- LOD frame and material import may require glTF-aware Unity importer and tangent recomputation for normal maps; smoothness mask conversion per URP shader not yet tested.

Next: authentic eave-bracket and ridge design using legally available close-up documentary photographs, real tile PBR roughness/normal tests, then a structurally correct full-tower silhouette. A user-authorized Unity integration gate would follow only once art assets meet visual standards.
