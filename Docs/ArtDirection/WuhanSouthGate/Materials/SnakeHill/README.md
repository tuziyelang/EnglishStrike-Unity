# Snake Hill / Wuhan street photogrammetry material pack V1

These **9 original JPEG derivative texture maps** are from 3 genuine photogrammetric CC0 ambientCG resources. This is **real deliverable texture imagery** rather than generated fake stone or flat colors. **It is not an accurate recreation of Wuhan landscape**, and no terrain mesh has been textured with these maps yet.

## Materials
- **Ground106** from https://ambientcg.com/a/Ground106 — generic soil / dry forest ground; candidate ground surface.
- **Rock051** from https://ambientcg.com/a/Rock051 — mossy / layered stone candidate for landscaped slope or retaining stone; **NOT verified to match Snake Hill's actual rock**.
- **Bricks097** from https://ambientcg.com/a/Bricks097 — traditional-looking mixed masonry surface; **not evidence that this exact brick exists next to Yellow Crane Tower**.

Source archives: `Ground106_1K-JPG.zip`, `Rock051_1K-JPG.zip`, `Bricks097_1K-JPG.zip`, all from ambientCG. Each source image was resampled to **512×512 JPG** with Pillow. The ZIP contains `Color`, `NormalGL`, `Roughness` for each asset, plus a JSON file manifest with **per-map SHA256 and attribution URLs**. Copyright/license: **CC0 1.0 Universal**, as explicitly documented at https://docs.ambientcg.com/license/ . Commercial usage is permitted, original author credit appreciated (but not required).

## File transfer integrity

The original verified `SnakeHill_CC0_3Materials_PBR512_v1.zip` is **522,734 bytes** SHA256 **`b9bbd71c65fbb77ae1fdd4cb89ce4e416489f440b82a660f6d60b02ed60ca266`**. GitHub originally accepted the binary as four files because the transport has bounded payloads. The `.part01–04` files contain **RAW binary chunks of the ZIP, not encoded text**:

- `...zip.part01` = 138,000 bytes
- `...zip.part02` = 138,000 bytes
- `...zip.part03` = 138,000 bytes
- `...zip.part04` = 108,734 bytes

Reconstruct and verify the complete ZIP using:

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Materials/SnakeHill/unpack_snakehill_materials.py
```

The script checks byte lengths, SHA256, ZIP CRC and expected file count before extracting to `Extracted/`. Do not claim the textures were imported into Unity merely because the pack exists on GitHub.

## Import into Unity URP later (Codex, after user approves resuming)

- Color maps: sRGB / Albedo.
- `NormalGL` maps: tangent space, Linear, Texture Type Normal Map; verify green channel flip in the actual URP shader/import.
- `Roughness`: linear source with **smoothness = 1 - roughness**, repack masks or invert, don't feed straight into URP smoothness.
- Correct physically plausible UV density/tiling at standing first-person eye height; use triplanar if appropriate for slopes, blend grass/stone surfaces by terrain masks. Never wrap a 512px brick texture over an entire 500m hill.
- Source maps are generic. Road width, walls, stairs, buildings, tree positions and slope local details require real photographs/site evidence.
- Game performance and low-LOD choices depend on eventual Android device GPU. Texture sizes 512 are an initial mobile balance, not a tested quality setting.

**Project status:** Data, clean single-mesh Snake Hill GLB and PBR pack now available in GitHub **Draft PR #8**. **No Unity Editor, build, gameplay scene, FPS test, or photoreal render validated.** Codex/Muse don't need instructions yet.
