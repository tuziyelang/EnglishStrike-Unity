# Wuhan Snake Hill elevation asset V1 — source-grounded DEM, not a survey

**New, real geospatial data input** from public Mapzen Terrain Tiles / AWS (Skadi SRTM & related terrain sources), acquired 2026-10-20. Unlike our old `WuhanFlatTerrain` assumption, this records the hill and park's vertical form from a genuine DEM rather than inventing a flat landscape.

* Source tile: `https://s3.amazonaws.com/elevation-tiles-prod/skadi/N30/N30E114.hgt.gz`.
* Original tile gzip SHA-256: `6771bf0c7235b55d2d25278a80022a47e8398d8c1fb0e573b273e84cda02ba81`.
* Metadata/license registry: https://registry.opendata.aws/terrain-tiles/ ; provider attribution: https://github.com/tilezen/joerd/blob/master/docs/attribution.md .
* Courtesy credit: **SRTM terrain data courtesy of the U.S. Geological Survey; Mapzen Terrain Tiles**. Separate OSM licensing stays ODbL and needs **© OpenStreetMap contributors**.
* WGS84 bbox west 114.2949 east 114.3003 south 30.5443 north 30.5497, matching the existing OSM source bounds.
* Native DEM is approximately 30m sample spacing; **resampling to 65×73 does not create real 8m survey accuracy**. Datum approximate EGM96; radar artifacts, landcover and georegistration errors are possible.

## Exact deliverables

| Asset | Meaning | SHA256 |
|---|---|---|
| `Wuhan_SnakeHill_65x73_HeightCentimeters.png` | 16-bit grayscale PNG, cm absolute approximate height (65 × 73); **do not read as ordinary 8-bit color texture** | `e3af7ace63e53329c3875d5bc58908ca88ad782e651c8d853a9602e6df25c6a9` |
| `Wuhan_SnakeHill_65x73_HeightCM.csv` | Lossless text grid: 73 rows north→south, 65 columns west→east, integer cm; human-auditable | `7e4fbe6282339a77018e7abf735017e14b8c9606607ffacd5b8be86ced06b6b1` |
| `Wuhan_SnakeHill_DEM_Metadata.json` | Source, datum, projection, checksum and limitations | See JSON |
| `read_wuhan_terrain.py` | Deterministic stdlib Python grid reader & bilinear interpolation | Source |

## Sample elevation evidence (EGM96-ish DEM, not surveyed curb or building height)

| Point | Lon,Lat | Height |
|---|---|---|
| Yellow Crane Tower OSM center | 114.297043, 30.547084 | **61.71m** |
| Yellow Crane Tower South Gate | 114.299098, 30.545719 | **44.40m** |
| East Road segment east point | 114.2998925, 30.5454695 | **43.84m** |
| East Road segment west point | 114.2989991, 30.5455614 | **44.67m** |
| Entire 518×597m excerpt | | approx **29.38–73.63m** |

The ~17m difference between gate and tower supports the Snake Hill rise that was missing in previous flat studies; DEM doesn't prove any precise walkway/courtyard heights or whether the point includes rooftops and vegetation. Don't artificially add slopes based on guessed numbers.

## Read data

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Terrain/read_wuhan_terrain.py
```

For `WuhanSample`, preserve current GeoConverter X/Z mapping; Unity Y should be `sample_height_m - chosen documented_reference_height_m` only after checking against known ground controls. Unity Editor does not necessarily preserve PNG R16 on automatic texture import; prefer decoding the CSV in a dedicated Editor importer and testing a few control points first.

**Status:** Data bytes actually in repository. No Unity mesh/scene import, real screenshots, Android tests, or building foundation survey performed. User asked to finish art before restarting Codex/Muse; no merges or Cloud Build.
