import fs from 'node:fs';
import path from 'node:path';

// Run from the repository root: node tools/verify-roof-pbr-meta.mjs
const root = process.argv[2] || 'Assets/EnglishStrike/ArtSource/WuhanRoofPBR';
const materials = ['glaze', 'lacquer', 'timber'];
const channels = { BaseColor: [0, 1], Normal: [1, 0], MetallicSmoothness: [0, 0] };
let failed = 0;
for (const material of materials) {
  for (const [channel, [type, srgb]] of Object.entries(channels)) {
    const file = path.join(root, `${material}_${channel}.png.meta`);
    try {
      const src = fs.readFileSync(file, 'utf8');
      const actualType = Number(src.match(/^\s*textureType:\s*(\d+)/m)?.[1]);
      const actualSrgb = Number(src.match(/^\s*sRGBTexture:\s*(\d+)/m)?.[1]);
      const mip = Number(src.match(/^\s*enableMipMap:\s*(\d+)/m)?.[1]);
      if (actualType !== type || actualSrgb !== srgb || mip !== 1) {
        console.error(`FAIL ${file}: textureType=${actualType} sRGB=${actualSrgb} mip=${mip}; expected ${type}/${srgb}/1`);
        failed++;
      }
    } catch (error) {
      console.error(`FAIL ${file}: ${error.message}`);
      failed++;
    }
  }
}
if (failed) process.exitCode = 1;
else console.log('PASS: 9 Wuhan roof PBR import metadata files (type, sRGB, mipmaps)');
