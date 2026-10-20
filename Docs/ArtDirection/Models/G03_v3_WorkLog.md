# G-03 robot — Blender hard-surface V3 prototype (not a production asset)

Last updated: 2026-10-20

## Actual state and URLs

- Hosted, editable **Blender project revision 3**: https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed
- Approved source shape: `Docs/ArtDirection/Originals/` G03 front/back PNGs. Do not confuse the original 2D reference with a rigged production mesh.
- Render preview from actual Blender camera: `G03_v3_WhiteArmor_RenderPreview.jpg`.
- Source patch: `Source/G03_v3_WhiteArmor_Blender_Patch.py`. **Not self-contained**: runs against pre-existing G03 v2 model in the linked Blender project, then adds tapered armor geometry / frame parts.
- Blender generated an actual downloadable **GLB** for project revision 3 (1,674,628 bytes), verified to exist as a committed hosted scene export, but the binary is **not yet stored in GitHub**. This is a real, currently known delivery limitation, not an uploaded file.
- Project v3 mesh count: **181 mesh objects** (89 new hard-surface mech parts); camera preview rendered at 640×750.
- Styling: white armored robot, large stepped shoulder pauldrons, gun arm, dark mechanical frame, red optic visor and chest weak-point. Major structural parts remain independent editable meshes.

## Remaining blockers / quality gate

The actual render was inspected and is **still too boxy / toy-like** compared to the approved realistic robot illustration. Do not install it as final art or claim production quality. Also not done: clean rig/skin or articulated animation clips, mobile/URP materials, normal maps/PBR textures, validated colliders/weak-point hit registration, scale/axis pipeline, Unity compilation, PlayMode, device FPS, Android APK.

Source runs only in the original 3D Jutsu Blender scene. Do not attempt to run it in a blank Blender scene as though it creates a complete robot from scratch. Unity/Codex should continue HUD integration/validation independently. Any model integration is a separate review step after asset quality reaches acceptable standard.

No merge to main or Cloud Build used.
