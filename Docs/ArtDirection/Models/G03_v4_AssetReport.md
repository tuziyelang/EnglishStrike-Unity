# G-03 Ground Combat Robot — true 3D hard-surface V4 milestone

**Date:** 2026-10-20 · **Scope:** art R&D only · **Status:** working editable 3D prototype, **NOT** approved final character.

## Actual files (no user handoff needed)

- `G03_v4_HardSurface_Robot.glb.xz` — real XZ-compressed GLB. XZ **226,136 bytes**, SHA256 `159da12c1b920302dd46509dfad06214074681e060d8cbc940e3faa09964254a`. Uncompressed GLB **3,135,964 bytes**, SHA256 `ed15c1f6ce560951a335bd8ab133fda206ee8dcfb5854a48899e32049575a236`.
- `G03_v4_FRONT_Preview.jpg`, `G03_v4_BACK_Preview.jpg` — **actual Blender camera renders** (not concept/illustrative images) at 680×760.
- `Source/g03_v4_fabricate.py` — 3D Jutsu Blender 5.2 authoring script. Running it on an empty Blender scene produces the edited robot in full; the V4 scene **replaces** prior V3 geometry, but prior project revisions are preserved remotely.
- Hosted Blender project https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed — inspect **revision 4**.

## Physical geometry validation performed

- Parsed exported GLB 2.0 via `struct/json`; header magic valid, declared byte length matches actual.
- Export contains **274 genuine mesh primitives** in **290 scene nodes**, **50,304 indexed triangles**, **11 material instances** and **zero baked animations**; Blender source scene holds **8 semantic sockets**.
- Designed around an approximately **3.2 m** tall biped in meters, facing Blender -Y. Real model includes chamfered polygonal torso and shoulder plates, shin lofts, separately named pistons/joints, fingers, wrist gun, layered 6-sided red chest core.
- Contains named anchors `SOCKET_CoreHitPoint`, `SOCKET_RobotHead`, `SOCKET_LeftHand`, `SOCKET_RightHand`, `SOCKET_LeftMuzzle`, `SOCKET_Eyes`, `SOCKET_FootL`, `SOCKET_FootR`.
- The robot's source was independently compiled as valid Python and a real Blender operation created revision 4. Both front and rear views were rendered, retrieved and visually inspected.
- Materials approximate painted ivory armor, graphite joints, metallic actuators, orange hazard markings and emissive red weak points. Material colors and emission strength will need Unity/URP visual QA.

## Extraction and inspection

```bash
python3 - <<'PY'
from pathlib import Path
import lzma, hashlib
p=Path('Docs/ArtDirection/Models/G03_v4_HardSurface_Robot.glb.xz')
assert hashlib.sha256(p.read_bytes()).hexdigest()=='159da12c1b920302dd46509dfad06214074681e060d8cbc940e3faa09964254a'
data=lzma.decompress(p.read_bytes())
assert hashlib.sha256(data).hexdigest()=='ed15c1f6ce560951a335bd8ab133fda206ee8dcfb5854a48899e32049575a236'
out=p.with_suffix('')
out.write_bytes(data)
print('Verified:',out,len(data))
PY
```

**Unity instructions:** Don't merge this branch, replace enemies or build an APK merely because the prototype exists. Codex should continue HUD PR #9 tests. When 3D visual design is accepted, import using an explicit glTF importer (glTFast or verified pipeline). Check Blender -Y forward orientation, pivot, scale, emission, mechanical bone hierarchy, materials, collider and Android framerate. 50K triangles/robot may require optimized LODs.

## Remaining quality issues (blocking production)

Compared to the user-approved G-03 concept image, the v4 silhouette is stronger than V3, but studio renders **still look too simplified and clean**. Missing: production-quality PBR albedo/normal/roughness maps and realistic wear, fully art-directed detailed face/arm armor, real rigged animation (idle/walk/shoot/hit), mobile LODs and final functional red-core collider. **No Unity compilation, Editor screenshots or Android testing.**

This is original procedural geometry using the user-approved image for design direction; it does not reproduce copyright assets from existing commercial games.

No GitHub merge, Cloud Build or paid model generation performed.
