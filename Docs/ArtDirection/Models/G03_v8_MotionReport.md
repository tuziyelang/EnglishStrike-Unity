# G-03 V8 — Real GLB with four *packed* mechanical motions

**Date:** 2026-10-20. Development art asset, not a tested Unity prefab or approved final-quality character.

## Delivered files
- **Actual binary:** `G03_v8_4MotionsPacked.glb.xz` in this directory. Decompress with Python lzma to `G03_v8_4MotionsPacked.glb`.
- XZ size 243,956 bytes; SHA256 `15988364bc482f1c4ddb716b996fb46296684e4a3e368e3cf61e455d632a8e7e`.
- GLB size 3,213,284 bytes; SHA256 `9226aca25336d49429141df63aa1b4aef031f50dedaee05a4b18e5b7558e5350`.
- `G03_v8_Motion_ContactSheet.jpg` — three **actual Blender frame renders** (walk frame79, fire frame117, hit frame147), not concept images. Studio scene background is not part of the game's environment.
- `Source/g03_v6_motion_fixed.py` — adds three separate Blender Actions to an already-built G03 V5 scene, preserving each with fake user.
- `Source/g03_v8_pack_motion.py` — exports the four source Actions by writing one active packed Action with named clip timeline markers. This new script is robust to .001 Blender duplicate action suffixes.
- `G03_v8_clip_ranges.json` — exact clip frame and time ranges.

## Actual validation
Blender 5.2 project **revision 8** (https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed) has 15-bone mechanical hierarchy. Source clips and the final packed action were created and sampled in Blender. Exported GLB 2.0 was parsed after downloading: length matched header, 274 real mesh primitives, **one exported animation containing 45 channels**, duration 5.4333s (at 30fps), skin descriptor has 15 joints.

**Do not call this four distinct selectable glTF clips.** The hosted 3D export pipeline exported only its current Action. As a workaround, the source Actions have been packed into *one* time sequence with four named ranges:
- Idle: frames 1–65, 0.000–2.133s, loop.
- Walk: frames 71–103, 2.333–3.400s, loop.
- Fire: frames 111–134, 3.667–4.433s, nonloop.
- Hit: frames 141–164, 4.667–5.433s, nonloop.

These ranges must be separated or driven by time on the Unity side; behavior with glTFast (or other GLB importer) **has not been tested**. The animation uses *bone-parented rigid pieces*; despite one glTF skin descriptor, mesh nodes do not reference vertex-weight skinning. Not a humanoid rig with retargeting.

Source Actions may be reconstructed by running `Source/g03_v4_fabricate.py` in Blender on a fresh scene, then `Source/g03_v5_rig_idle.py`, then `Source/g03_v6_motion_fixed.py`, then `Source/g03_v8_pack_motion.py`. For V4/V5 source see previous commits and files in this directory. No copyrighted third-party meshes.

## Remaining limits
The original G-03 design called for near-AAA sci-fi mech detail. Current render remains visually simplified; the fire recoil is small and must be made more readable, animation lacks locomotion/root motion and gait foot-lock validation, no credible hit/despawn sound or particles. No normal map/roughness texture bake, optimized LODs, mobile quality verification, Unity build or physical Android gameplay test. Approx 50k tris for hero robot may be too heavy for numerous spawned enemies.

**Do not silently replace stable-game enemies or consume Unity Cloud Build minutes to test this prototype.** Codex owns Unity integration; ChatGPT owns art. PR #9 should finish validation independently. No merge to main.
