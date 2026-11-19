import fs from 'node:fs';

export function auditGlb(buffer) {
  const errors = [];
  if (buffer.length < 20 || buffer.toString('ascii', 0, 4) !== 'glTF') throw Error('Invalid GLB magic/header');
  if (buffer.readUInt32LE(4) !== 2) throw Error('GLB version must be 2');
  if (buffer.readUInt32LE(8) !== buffer.length) throw Error('GLB declared length differs from file length');
  const jsonLength = buffer.readUInt32LE(12);
  if (buffer.toString('ascii', 16, 20) !== 'JSON' || jsonLength % 4 !== 0 || 20 + jsonLength > buffer.length) throw Error('Invalid GLB JSON chunk');
  const gltf = JSON.parse(buffer.subarray(20, 20 + jsonLength).toString('utf8'));
  const textures = gltf.textures ?? [], images = gltf.images ?? [], samplers = gltf.samplers ?? [];
  const used = new Set(gltf.extensionsUsed ?? []), required = new Set(gltf.extensionsRequired ?? []);
  for (const [i, t] of textures.entries()) {
    const basis = t.extensions?.KHR_texture_basisu;
    if (basis) {
      if (!used.has('KHR_texture_basisu')) errors.push(`texture ${i}: KHR_texture_basisu absent from extensionsUsed`);
      if (!Number.isInteger(basis.source) || basis.source < 0 || basis.source >= images.length) errors.push(`texture ${i}: invalid KTX2 image source`);
      else if (images[basis.source].mimeType !== 'image/ktx2') errors.push(`texture ${i}: BasisU source is not image/ktx2`);
    } else if (!Number.isInteger(t.source) || t.source < 0 || t.source >= images.length) errors.push(`texture ${i}: invalid image source`);
    if (t.sampler !== undefined && (!Number.isInteger(t.sampler) || t.sampler < 0 || t.sampler >= samplers.length)) errors.push(`texture ${i}: invalid sampler`);
  }
  if (required.has('KHR_texture_basisu') && !used.has('KHR_texture_basisu')) errors.push('Required BasisU extension not declared used');
  for (const [i, m] of (gltf.materials ?? []).entries()) {
    const refs = [m.pbrMetallicRoughness?.baseColorTexture, m.pbrMetallicRoughness?.metallicRoughnessTexture, m.normalTexture, m.occlusionTexture, m.emissiveTexture];
    for (const ref of refs) if (ref && (!Number.isInteger(ref.index) || ref.index < 0 || ref.index >= textures.length)) errors.push(`material ${i}: invalid texture index`);
  }
  return { ok: errors.length === 0, errors, textureCount: textures.length, ktx2TextureCount: textures.filter(t => !!t.extensions?.KHR_texture_basisu).length, requiresKtx2: required.has('KHR_texture_basisu') };
}
if (process.argv[1] && import.meta.url === new URL(`file://${process.argv[1]}`).href) {
  let failed = false;
  for (const path of process.argv.slice(2)) {
    try { const report = auditGlb(fs.readFileSync(path)); console.log(JSON.stringify({path, ...report})); if (!report.ok) failed = true; }
    catch (e) { console.error(`${path}: ${e.message}`); failed = true; }
  }
  if (process.argv.length < 3) { console.error('Usage: node tools/audit-glb-textures.mjs file.glb [...]'); process.exitCode = 2; }
  else if (failed) process.exitCode = 1;
}
