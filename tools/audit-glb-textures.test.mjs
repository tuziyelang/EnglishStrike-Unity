import test from 'node:test';
import assert from 'node:assert/strict';
import {auditGlb} from './audit-glb-textures.mjs';
function glb(doc) { const json = Buffer.from(JSON.stringify(doc)); const len = Math.ceil(json.length / 4) * 4; const out = Buffer.alloc(20 + len, 32); out.write('glTF',0); out.writeUInt32LE(2,4); out.writeUInt32LE(out.length,8); out.writeUInt32LE(len,12); out.write('JSON',16); json.copy(out,20); return out; }
const valid = {asset:{version:'2.0'},extensionsUsed:['KHR_texture_basisu'],extensionsRequired:['KHR_texture_basisu'],images:[{mimeType:'image/ktx2',bufferView:0}],textures:[{extensions:{KHR_texture_basisu:{source:0}}}],materials:[{pbrMetallicRoughness:{baseColorTexture:{index:0}}}]};
test('valid KTX2 material reference',()=>assert.equal(auditGlb(glb(valid)).ok,true));
test('invalid KTX2 image index',()=>assert.match(auditGlb(glb({...valid,textures:[{extensions:{KHR_texture_basisu:{source:4}}}]})).errors.join(),/invalid KTX2/));
test('invalid material texture index',()=>assert.match(auditGlb(glb({...valid,materials:[{normalTexture:{index:9}}]})).errors.join(),/invalid texture/));
test('missing extension declaration',()=>assert.equal(auditGlb(glb({...valid,extensionsUsed:[]})).ok,false));
test('bad GLB length',()=>{const b=glb(valid);b.writeUInt32LE(0,8);assert.throws(()=>auditGlb(b),/length/)});
test('wrong KTX2 mime type',()=>assert.match(auditGlb(glb({...valid,images:[{mimeType:'image/png'}]})).errors.join(),/not image\/ktx2/));
