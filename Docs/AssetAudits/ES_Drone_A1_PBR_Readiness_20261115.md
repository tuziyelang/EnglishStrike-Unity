# ES_Drone_A1 OBJ geometry and PBR readiness audit

Source: `Assets/EnglishStrike/ArtSource/Combat/ES_Drone_A1.obj` at blob `26a23f27322cec345bd200d6d0b9d7bc0d8bc766` (audited 2026-11-15).

A direct line-by-line inspection found **1,248 vertex positions**, **2,356 polygon faces**, **zero `vt` texture coordinates**, and **zero `vn` authored vertex normals**. All inspected face vertex indices were in range; no face had fewer than three indices or repeated vertex indices. This is a source-format inspection, **not** a render or Unity import test.

## Consequences and acceptance gate

- This particular source OBJ cannot directly provide UV-mapped PBR texture coordinates. Assigning base-color/normal/ORM textures does not make it a verified textured PBR model.
- `s off` requests flat shading in the source; Unity may recalculate normals, but that result is unverified.
- Do not claim that the drone has passed the high-fidelity render gate based on this source alone.
- Before using this asset as a final drone: supply an approved high-quality model with valid UV0 and suitable normals/tangents, document its license, inspect material-to-texture links, render the actual model, and verify import in Unity Editor.

## Reproduction

Count OBJ lines beginning with `v `, `vt `, `vn `, and `f `; parse the first slash-separated integer of each face token as an OBJ vertex index. For this file, the counts above and zero out-of-range/repeated face indices are the expected results. No model geometry or materials were modified by this audit.
