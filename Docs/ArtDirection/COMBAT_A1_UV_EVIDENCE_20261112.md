# Combat OBJ UV evidence — 2026-11-12

Read-only audit of the actual OBJ files on branch `tool/obj-uv-degenerate-audit-20261112-1506` using GitHub file contents. Each face was checked for a texture-coordinate index; `vt` records were counted. This is **not** a rendering or Unity import test.

| Source OBJ | Faces | vt records | Faces lacking UV references |
| --- | ---: | ---: | ---: |
| ES_Drone_A1.obj | 2356 | 0 | 2356 |
| ES_Sentry_A1.obj | 2328 | 0 | 2328 |
| ES_XR24_A1.obj | 976 | 0 | 976 |

Paths: `Assets/EnglishStrike/ArtSource/Combat/`.

**Finding:** all three legacy A1 meshes have no texture UVs, so they cannot directly use UV-based PBR base-color or tangent-space normal maps. This is a concrete blocker for upgrading these specific meshes, not evidence that higher-quality candidate assets lack UVs. The existing Maul / Laser Rifle candidates must be evaluated separately.

**Next action:** prioritize a licensed high-quality UV-unwrapped asset and real material/texture integration, rather than automatically unwrapping the low-quality A1 placeholders. Check source UVs, normal maps, and license before any Unity import attempt. No geometry was modified and no rendering or FPS claim is made.
