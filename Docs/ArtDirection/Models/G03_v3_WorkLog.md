# G-03 robot — Blender hard-surface V3 prototype (not a production asset)

Last updated: 2026-10-20

## Actual state and URLs

- Hosted, editable **Blender project revision 3**: https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed
- Approved source shape: `Docs/ArtDirection/Originals/` G03 front/back PNGs. Do not confuse the original 2D reference with a rigged production mesh.
- Render preview from actual Blender camera: `G03_v3_WhiteArmor_RenderPreview.jpg`.
- Source patch: `Source/G03_v3_WhiteArmor_Blender_Patch.py`. **Not self-contained**: runs against pre-existing G03 v2 model in the linked Blender project, then adds tapered armor geometry / frame parts.
- Blender revision 3 generated a real **GLB** (1,674,628 bytes, SHA256 `725829bfe84225ce2d4e9a7e51d44339f6ab2f20e4675e1d6b21caa54879e44a`), now backed up in GitHub as **`G03_v3_WhiteArmor_Prototype.glb.xz`** (152,860 bytes, XZ-compressed, SHA256 `ced71ea2b3302611b33b366440234b1cc8d3eba345827ffcfeb204ced7dab69f`). This is a real Blender-exported 3D model, **not yet final quality**; decompress before importing into Unity.
- Project v3 mesh count: **181 mesh objects** (89 new hard-surface mech parts); camera preview rendered at 640×750.
- Styling: white armored robot, large stepped shoulder pauldrons, gun arm, dark mechanical frame, red optic visor and chest weak-point. Major structural parts remain independent editable meshes.

## Unpack the actual model

From the project root (after checkout):

```bash
python3 - <<'PY'
import lzma, pathlib, hashlib
p=pathlib.Path('Docs/ArtDirection/Models/G03_v3_WhiteArmor_Prototype.glb.xz')
raw=lzma.decompress(p.read_bytes())
assert hashlib.sha256(raw).hexdigest() == '725829bfe84225ce2d4e9a7e51d44339f6ab2f20e4675e1d6b21caa54879e44a'
out=p.with_suffix('')
out.write_bytes(raw)
print(out, len(raw))
PY
```

This creates `G03_v3_WhiteArmor_Prototype.glb`. This model is a **prototype** and currently contains a display-stage environment; before use in a real enemy prefab, isolate the hero robot meshes and verify scale, pivot, normals, robot's red weak point, and material compatibility. No automated import or Unity tests have run.

## Remaining blockers / quality gate

The actual render was inspected and is **still too boxy / toy-like** compared to the approved realistic robot illustration. Do not install it as final art or claim production quality. Also not done: clean rig/skin or articulated animation clips, mobile/URP materials, normal maps/PBR textures, validated colliders/weak-point hit registration, scale/axis pipeline, Unity compilation, PlayMode, device FPS, Android APK.

Source runs only in the original 3D Jutsu Blender scene. Do not attempt to run it in a blank Blender scene as though it creates a complete robot from scratch. Unity/Codex should continue HUD integration/validation independently. Any model integration is a separate review step after asset quality reaches acceptable standard.

No merge to main or Cloud Build used.
