# English Strike — Yellow Crane Tower roof bay V6 (3D candidate)

**2026-10-21 — Source branch `feature/art-direction-catalog-20261019`. This is a real reconstructable GLB export with original authored procedural PBR images, NOT the final Yellow Crane Tower or an accepted Unity game level.**

## Actual output and quality gate
| Asset | Meshes | Triangles | Unpacked GLB bytes | Actual validation |
|---|---:|---:|---:|---|
| LOD0: near range | 6 | 31,852 | 1,655,724 | glTF 2.0 header, mesh indices, UV0, normals, six PBR materials, 18 embedded images |
| LOD1: mid range | 6 | 10,344 | 969,116 | same structural and integrity gates |
| LOD2: distance | 6 | 5,464 | 857,684 | same structural and integrity gates |

**Files actually in GitHub:** `roofbay_v6_build.py` is the reproducible Python 3 / numpy / Pillow exporter script. Each `Huanghelou_RoofBayV6_LOD{0,1,2}_PBR.glb.xz.partNN` is binary (180000 bytes per full chunk). These 16 pieces were transferred directly to the user's authorized private repository and **each received Git SHA1 was independently compared to original payload**.

Reassemble and validate (Python standard library, no Git LFS, no manual forwarding to Muse/Codex):

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV6/unpack_and_validate.py
```

This produces 3 self-contained binary GLBs. They are split for connector reliable upload, not because the GLBs depend on the other scenes. The script asserts length, Git SHA1 of each piece, compressed SHA256, decompressed GLB SHA256, glTF 2.0 header, 6 mesh/materials and actual indices, UV0/normals, 18 embedded image maps. It never changes the original engine or game branch.

**Model contents:** single independent 15m-wide upward-curling roof bay with barrel-ish separate surface tile rows, gold tile edge/ridge, shadow underlayer, brown rafters, green dougong bracket suggestion, timber beam and red support pillars. Six material families (glaze/ridge/timber/lacquer/bracket/shadow), with original procedurally generated albedo + metallic/roughness-packed G + OpenGL tangent normal, 256×256 per map and embedded in the portable GLB. No outside proprietary third-party 3D mesh, no photos falsely sold as scanned texture. Model authorship can be traced to the script.

**Source of architectural inspiration:** existing [Gary Lee Todd/Wikimedia Commons CC0 Yellow Crane Tower real reference](../RealPhotoGuide/README.md). The user's AI-generated 3-angle images specify aesthetics and light, not measured geometry. This V6 is not verified accurate architecture or an exact excerpt from the real building; do not simply replicate it 5 times to create a finished tower. Compare against photo and improve eaves silhouette, wood brackets and roof curvature.

## Outstanding failures and safety
- **Not photoreal or artist-approved final:** material color and geometry are procedural studies. No consistent two-view photography match, real measured roof curve, high-res photographed gold tile texture, realistic wear and occlusion bake.
- **Unity URP / Android NOT TESTED**. GLB is Y-up metres; normal textures require importer-generated tangent space. Roughness packed in G as glTF expects; Unity URP may need smoothness inversion and mask repack. Texture wrapping, scene world origin and collision must be checked.
- All four current scene aspects need future finishing: actual landmark/facade, real stone base + Snake Hill positioning, garden vegetation, road-to-gate sight lines. Retain rejected old V4/V5 prototype as reference only; no finished level.
- No Codex, no Muse, no Unity Cloud, no main merge and no APK build on this change.

**Status: GLB file-integrity pass; visual direction still being improved; historical building fidelity and runtime status unapproved.**
