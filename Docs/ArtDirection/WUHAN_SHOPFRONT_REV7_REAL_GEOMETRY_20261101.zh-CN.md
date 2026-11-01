# Wuhan Shopfront rev7 — real 3D utility details (2026-11-01)

**Candidate only. NOT photoreal quality approved, NOT a Unity screenshot or playable scene.**

This independent incremental branch is based on the existing rev6 native-shopfront Draft PR #19, which in turn depends on the Wuhan art PR #14. It does **not** modify `main`, merge a PR, replace gameplay assets, or trigger Unity/Muse/Codex/paid generation.

## What actually changed in the 3D scene

The existing editable 3D Jutsu Blender scene was advanced from **revision 6 to 7**, preserving all 25 original shopfront meshes and their PBR texture work. Six new, physically modeled, separately editable mesh objects add a zinc rain gutter and downpipe, pipe clamps, hanging service wiring, facade cable anchors, two electric meter enclosures and meter panel details. The added geometry contains **324 vertices, 560 triangulated faces, 6 mesh objects and 4 scalar-PBR materials**. Its source is the actual committed Blender revision, not a concept picture.

**Source 3D scene and actual EEVEE camera render:** [3D Jutsu project (revision 7)](https://higgsfield.ai/3d-jutsu/0450492e-98df-4a22-b3bf-aea8e65fd811). Render artifact `1d075a90bd609211bc13affa9456e559` was produced from `CAM_Main` at 800×620 on 2026-11-01; operation `shopfront-r7-drainage-utilities-fixed-20261101`. Earlier rev6 render was separately captured for visual comparison. The real before/after images are preserved as a **self-contained offline HTML** in `Docs/ArtDirection/RenderEvidence/ES_Wuhan_Shopfront_rev7_actual_Blender_before_after_20261101.html` (open it locally in a browser; it embeds both actual Blender renders, not concept images). These are Blender renders, **not Unity URP**.

## Git source for real 3D details

`Assets/EnglishStrike/ArtSource/WuhanArchitecture/ShopfrontRev6Native/ES_Wuhan_Shopfront_R7_Details.obj` contains the actual mesh vertices and 560 triangle faces exported from the Blender scene. The sibling MTL and JSON manifest preserve the four material names and numeric PBR values. Coordinates are in Blender **Z-up metres**. Unity's OBJ import axis conversion, mesh scale, orientation, material binding and shading must be verified before scene use. **No UVs or new photographic textures** are claimed for these details. For the existing rev6 base building and PBR maps, use the files and opt-in importer already in PR #19.

Run `python3 tools/verify-wuhan-shopfront-r7-details.py` to validate face indices, object/material counts and nondegenerate triangles. The validation proves geometry integrity, not final quality.

## Visual judgment and remaining gates

The actual Blender render was inspected against the earlier rev6 view. The gutter, downpipe and utility wiring add local construction cues, but the complete building still reads as a small stylized diorama. It is **far below** the approved realistic Wuhan street/Yellow Crane Tower look. No scene-scale photogrammetry, real facade photographic textures, full continuous Wuhan street, Unity Editor 6.3 compilation/import, URP capture, Android APK or performance tests were performed. Gun/robot/drone/tower acceptance is unchanged.

The six new objects are an isolated candidate and can be discarded without touching rev6 or the default game. Do not promote or merge until visual and Unity checks pass.
