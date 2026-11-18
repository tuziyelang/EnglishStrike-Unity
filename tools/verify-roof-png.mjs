import fs from 'node:fs';
import path from 'node:path';

// Read-only source texture header audit, not Unity import or rendering validation.
const root = process.argv[2] || 'Assets/EnglishStrike/ArtSource/WuhanRoofPBR';
const materials = ['glaze', 'lacquer', 'timber'];
const channels = ['BaseColor', 'Normal', 'MetallicSmoothness'];
const signature = Buffer.from([137,80,78,71,13,10,26,10]);
export function inspectPng(bytes) {
  if (bytes.length < 33 || !bytes.subarray(0,8).equals(signature)) throw Error('invalid PNG signature or truncated header');
  if (bytes.readUInt32BE(8) !== 13 || bytes.toString('ascii',12,16) !== 'IHDR') throw Error('missing standard IHDR');
  const width = bytes.readUInt32BE(16), height = bytes.readUInt32BE(20);
  const depth = bytes[24], color = bytes[25], compression = bytes[26], filter = bytes[27], interlace = bytes[28];
  if (!width || !height || width > 16384 || height > 16384) throw Error('invalid or excessive texture dimensions');
  if (depth !== 8 || ![2,6].includes(color)) throw Error('expected 8-bit RGB or RGBA texture');
  if (compression !== 0 || filter !== 0 || interlace !== 0) throw Error('unsupported PNG encoding');
  return { width, height, channels: color === 6 ? 4 : 3 };
}
export function audit(rootDir) {
  let errors = 0;
  for (const material of materials) {
    for (const channel of channels) {
      const file = path.join(rootDir, `${material}_${channel}.png`);
      try {
        const info = inspectPng(fs.readFileSync(file));
        if (channel === 'MetallicSmoothness' && info.channels !== 4) throw Error('packed URP metallic/smoothness requires RGBA alpha');
        console.log(`PASS ${file}: ${info.width}x${info.height}, ${info.channels} channels`);
      } catch (e) { console.error(`FAIL ${file}: ${e.message}`); errors++; }
    }
  }
  return errors;
}
if (process.argv[1] && path.resolve(process.argv[1]) === path.resolve(new URL(import.meta.url).pathname)) {
  process.exitCode = audit(root) ? 1 : 0;
}
