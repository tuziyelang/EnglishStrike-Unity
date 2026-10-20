# Wuhan Snake Hill — Three CLEAN, verifiable DEM terrain GLB LODs

**Actual delivery** 2026-10-20: Unlike V1 roads/flat park and pre-DEM Yellow Crane Tower scene, these 3 **real binary 3D meshes** come from public Mapzen Terrain Tiles SRTM-derived DEM over the actual **518×597 metre** sample. They have *no camera/light/labels/street furniture or made-up buildings*; they are ready as standalone source assets for subsequent Unity import/review, **not an integrated Unity scene or a finished FPS environment**.

Source and preservation:
- Numeric heights in sibling `../Wuhan_SnakeHill_65x73_HeightCM.csv`, 16-bit PNG `../Wuhan_SnakeHill_65x73_HeightCentimeters.png`.
- The exact independent **Python standard library** exporter is `Source/build_terrain_lods.py`. It records the 1:1 local terrain coordinate scale, consistent with the existing Unity GeoConverter.
- `LODs_Validation.json` contains byte SHA256, bounds, counts, script outputs. An *independent second binary inspection* verified GLB declared byte counts, BIN bounds, vertex indices, vertex normals and all triangle windings point +Y.
- The actual Blender revision 2 of the same heightmap — *studio reference markers only* — is [3D terrain project](https://higgsfield.ai/3d-jutsu/1651c6b4-0a11-4664-9b9c-0a30a0204ca3), and `SnakeHill_V2_ActualBlenderRender.jpg` is a genuine Blender image, NOT Unity screenshot. The three exported **clean** GLBs exclude those markers.

| Asset | Grid | Real triangles | Compressed .xz SHA256 | Original .glb SHA256 |
|---|---|---:|---|---|
| `Wuhan_SnakeHill_TerrainOnly_LOD0.glb.xz` | 65×73 | **9,216** | `76bfac8677e73cc71669bf6390614a5a8cd87743ed2909ec67fa93c13427fa2f` | `ba9d9cd2e5a77b3b506fcc42d3a59dfd9e33dc2a88ec8bb8388c7dc1b24000f3` |
| `Wuhan_SnakeHill_TerrainOnly_LOD1.glb.xz` | 33×37 | **2,304** | `edbcfed6f91a4fcb5b1e1866d6e49b76d30e5a0b4a7141339f3107fb304ad5b2` | `c80a74862e367a0371eafe99f901040f7f0e54a9411ef9376ef6bf6e43664689` |
| `Wuhan_SnakeHill_TerrainOnly_LOD2.glb.xz` | 17×19 | **576** | `80191a5d36afab2171a00abc1ab44f6fdbf71d6525725c75fc265e98bf8f9166` | `b7b32efefcf30fb9260578ee4f9a1b55c511b16174b4e05e1b562a672efb2bb9` |

**Coordinate axes**: glTF/Unity **+X East, +Z South, +Y Up**. Projection parameters consistent with the project: `X=(lon-114.2976)*96200`, `Z=-(lat-30.5470)*110540`, `Y=height_EGM96_approx_m-40.0`. No positioning claims are made for inferred street furniture/building foundations. Terrain bound samples about x ±259.74m, z ±298.46m and vertical range about -10.62m..33.63m above the *chosen* 40m relative reference. Changing that local reference when integrating is allowed but must be explicit.

## Unpack and validate

```bash
python3 - <<'PY'
import hashlib,lzma
from pathlib import Path
root=Path("Docs/ArtDirection/WuhanSouthGate/Terrain/Meshes")
for n in range(3):
    p=root/f"Wuhan_SnakeHill_TerrainOnly_LOD{n}.glb.xz"
    raw=lzma.decompress(p.read_bytes())
    assert raw[:4]==b"glTF"
    p.with_suffix("").write_bytes(raw)
    print(n, len(raw), hashlib.sha256(raw).hexdigest())
PY
```

Direct reproduce from data on a workstation: 
```sh
python3 Docs/ArtDirection/WuhanSouthGate/Terrain/Meshes/Source/build_terrain_lods.py \
  --csv Docs/ArtDirection/WuhanSouthGate/Terrain/Wuhan_SnakeHill_65x73_HeightCM.csv \
  --out /tmp/wuhan-terrain-lods
```

**Critical limitations**: native Mapzen/SRTM source ~30m; LOD0 65×73 input was bilinearly resampled, not surveyed at 8m. Real elevation samples may have radar/buildings/vegetation errors. LOD0 height doesn't prove exact stairs, river embankment or foundation elevation. Visual vertex green gradient is only height debug, not actual vegetation map. These three models are not a finished scene, URP PBR materials, colliders or real Unity scene. Running the exporter did **not** build an APK, Unity, nor use Cloud Build. No changes to main or HUD PR #9.

Source credits: **SRTM terrain data courtesy of the U.S. Geological Survey; Mapzen Terrain Tiles**, https://registry.opendata.aws/terrain-tiles/ . OSM is a separate ODbL dataset, attribution **© OpenStreetMap contributors**.
