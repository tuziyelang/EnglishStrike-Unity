# G-03 V5 Rigged Mechanical Robot / Verified Idle Animation

**2026-10-20 — modeling & animation milestone, NOT production/game acceptance.**

## Exact files

- **Compressed actual 3D model:** `G03_v5_RiggedIdle.glb.xz` (234,444 bytes XZ; SHA-256 `a63bb943a4bee2c66929751ad20dbc166dab4c5fbead971f5db13832a3acefc8`).
- **Decompressed GLB:** 3,183,564 bytes; SHA-256 `b1bd8dd8e4ab4010b3189e363837cfbab6fe885f00af8d9bc5cf194d54c908d3`.
- **Authoring source:** `Source/g03_v4_fabricate.py` creates the entire robot from an empty Blender 5.2 scene; then `Source/g03_v5_rig_idle.py` adds its original rigid-piece armature and looped idle.
- **Actual render samples:** `G03_v5_Idle_Frame1.jpg` and `G03_v5_Idle_Frame17.jpg`, sampled from animated Blender revision 5. Final loop frame 65 rendered exactly as frame 1. The stills are not simulated concept images.
- Hosted 3D Jutsu original .blend project: https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed (revision 5). Existing V4 binary remains in same folder for rollback.

## Actual performed validations

1. Blender mutation produced revision 5 and a rig with **15 bones**. **282 mechanical parts** including 274 actual meshes and 8 named attachment empties were bone-parented, with **max rest-pose position shift of 0.0000003 m**.
2. Python GLB 2.0 binary parser verified declared file length equals actual. glTF contains **274 meshes**, **306 nodes**, **1 skin descriptor (15 joints)** and **1 animation containing 45 channels**. Animated joint nodes have their relevant rigid 3D mesh parts as children, e.g. `HEAD_CraniumHardShell → NeckHead → Spine → ROOT_Pelvis`.
3. Important precision: **no mesh node actually references a glTF skin**; it is a *rigid mechanical bone-parent hierarchy* where nodes inherit joint motion, **NOT a vertex-weighted SkinnedMeshRenderer**. Do not claim successful Unity humanoid retargeting or glTFast animation playback.
4. Authored 30 fps, keyframes at **1, 17, 33, 49, 65**, with frame 1 and 65 identical loop endpoints. Eye anchor moved **0.016002 m** at frame 17; seam position difference measured 0.
5. Three real Blender stills rendered for frames 1,17,65: frame1/frame65 image hashes matched; frame1/frame17 mean absolute pixel difference **2.2387** (RGB 0–255), about **6.58% of pixels** changed >8. Rest and peak images stored.
6. V4 geometry already inspected in front/back view: white ceramic armor, orange mechanical actuators, red chest core, 8 semantic anchor empties. Visual remains a *rough hard-surface prototype* vs original G-03 concept.
7. None of this checks Unity Editor, GLB import support, Input System, skinned animation/avatar, mobile performance or an Android APK.

## Extract the GLB (from repository root)

```bash
python3 - <<'PY'
from pathlib import Path
import hashlib, lzma
p = Path('Docs/ArtDirection/Models/G03_v5_RiggedIdle.glb.xz')
assert hashlib.sha256(p.read_bytes()).hexdigest() == 'a63bb943a4bee2c66929751ad20dbc166dab4c5fbead971f5db13832a3acefc8'
raw = lzma.decompress(p.read_bytes())
assert hashlib.sha256(raw).hexdigest() == 'b1bd8dd8e4ab4010b3189e363837cfbab6fe885f00af8d9bc5cf194d54c908d3'
out = p.with_suffix('')  # actual .glb
out.write_bytes(raw)
print('Verified real GLB:', out, len(raw))
PY
```

## Strict next-stage acceptance gates

- Detailed art review: G-03 must look like the approved **original** realistic white armored combat robot, not merely an articulated toy.
- Production textures (albedo/normal/metal/roughness), emission in Unity URP; improve hard-surface realism and wear.
- Correct measured scale and forward axis in Unity; weak-point colliders in the chest; damage FX.
- More animation clips: patrol/walk, fire/recoil, hit stagger, death/despawn; ensure they don't break AI/navmesh.
- Game-ready LOD and Android performance (V4: **50,304 indexed triangles** before LOD).
- Unity glTF importer must be established and validated; no glTF import automatically exists by virtue of having a GLB.

**Project workflow:** Codex is the main Unity developer; ChatGPT owns modeling/visual assets; Muse only aids legacy handoff. Do not merge into main or use Unity Cloud Build quota without user's explicit approval. PR #9 remains separate.
