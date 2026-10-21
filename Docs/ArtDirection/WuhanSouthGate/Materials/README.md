# Wuhan East Road mobile-ready CC0 PBR texture set V1

**Status:** 6 genuine surface texture images sourced from real-world **ambientCG photogrammetry assets** and resampled by ChatGPT; **not** a complete Unity material or a fully reconstructed Wuhan streetscape.

File: `WuhanStreet_CC0_2xMobilePBR_v1.zip` (149,384 bytes; SHA256 `752e82022369437da5773c42f88001341a2e96e16d4350c8cb9ff097c82ea3df`).

## Origin and usage permission

- `Asphalt033` – source https://ambientcg.com/a/Asphalt033, original `Asphalt033_1K-JPG.zip`; **surface-photogrammetry**.
- `Concrete048` – source https://ambientcg.com/a/Concrete048, original `Concrete048_1K-JPG.zip`; **surface-photogrammetry**.
- Both assets published by ambientCG as **Creative Commons CC0 1.0 Universal**. Official license: https://docs.ambientcg.com/license/ — commercial use, modification, inclusion of raw files in a game permitted, attribution not required; attribution nevertheless appreciated.
- Images in this package are modifications: **512×512 resized JPEG** for mobile testing, quality optimized. Only the 6 Color, NormalGL and Roughness maps were extracted, not original ZIPs/other maps.

## Package files and SHA-256

| Filename | Bytes | SHA256 |
|---|---:|---|
| `Asphalt033_512_Color.jpg` | 17205 | `72318fde79890566bcbc8e16dcd07c25c807d18d11105e95a8e5dd72f6867805` |
| `Asphalt033_512_NormalGL.jpg` | 34997 | `6dde6d51376feb33e9e24222efadf3ba19d00faaa86fa9ccd3eccba276c6eb1a` |
| `Asphalt033_512_Roughness.jpg` | 25845 | `f25f0399dc5d9e91ebbfff098b261ab28e0ae53365c9ee93a5e5a1711f18e257` |
| `Concrete048_512_Color.jpg` | 27603 | `2c2c025a079402d376065f295d75278551b206f9cf10a6e9534839b5f61eca6b` |
| `Concrete048_512_NormalGL.jpg` | 16259 | `70a88a23d5b1c4424b904268e548e8d03562514209173bcba1f52d88347b87c2` |
| `Concrete048_512_Roughness.jpg` | 27142 | `bb8102ad05d7adc589cad10b9093b5b4ed1705185674eea70392359dc2d15505` |

## Unity / URP import constraints

Extract ZIP to a new feature branch under `Assets/EnglishStrike/Art/Materials/WuhanStreet/` **after** existing HUD validation is done. Do not merge or build just to import materials.

- `Color`: sRGB enabled, base color. `NormalGL`: mark Texture Type NormalMap, treat as linear. Inspect green-channel convention with Unity URP import/shader; flip green only if actual tangent-space normals point the wrong direction.
- `Roughness`: linear image. URP Lit expects **smoothness**, so transform/invert roughness (`smoothness=1-roughness`) or use a compatible dedicated mask-map workflow. Do not feed raw roughness into smoothness slot without conversion.
- Place consistent real-world UV scale and check tiling/repetition vs 1.7m player eye. This is the critical path to photoreal road closeup; six small textures cannot alone create a full city.
- License source/derivatives are independent of the geospatial data; OSM way 105570787 remains **ODbL** and requires © OpenStreetMap contributors attribution.

## Status of actual scene

The separately hosted [Wuhan East Road 87m Blender lookdev project](https://higgsfield.ai/3d-jutsu/345564c5-422b-4175-ab70-90ae29717c24) uses authentic OSM centerline only. Sidewalks/lamps/trees/props are unverified style placeholders. Its current preview is a **very empty dark road**, **NOT** approved visual art, **NOT** photoreal Wuhan, and not Unity-tested. Project source: `../Models/Source/wuhan_eastroad_streetlookdev_v1.py`. The material ZIP is a separate step toward better surface fidelity, not proof the scene already looks good.
