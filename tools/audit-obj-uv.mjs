#!/usr/bin/env node
// Offline OBJ UV corner integrity gate; not a Unity import or visual-quality test.
import { readFileSync } from 'node:fs';
import assert from 'node:assert/strict';
export function auditObjUv(source) {
  let vertices=0, uvs=0, faces=0, missingUvCorners=0, invalidUvCorners=0;
  for (const [index,raw] of source.split(/\r?\n/).entries()) {
    const line=raw.trim();
    if (/^v\s/.test(line)) vertices++;
    else if (/^vt\s/.test(line)) {
      const coords=line.split(/\s+/).slice(1).map(Number);
      assert.ok(coords.length>=2 && coords.length<=3 && coords.every(Number.isFinite), `line ${index+1}: invalid UV`);
      uvs++;
    } else if (/^f\s/.test(line)) {
      const corners=line.split(/\s+/).slice(1);
      assert.ok(corners.length>=3, `line ${index+1}: face has fewer than 3 corners`);
      for (const corner of corners) {
        const parts=corner.split('/'), vertex=Number(parts[0]);
        assert.ok(parts.length<=3 && parts[0] && /^[-+]?\d+$/.test(parts[0]) && Number.isInteger(vertex) && vertex!==0 && (vertex>0 ? vertex<=vertices : -vertex<=vertices), `line ${index+1}: invalid vertex reference`);
        if (parts.length<2 || parts[1]==='') { missingUvCorners++; continue; }
        const uv=Number(parts[1]);
        if (!/^[-+]?\d+$/.test(parts[1]) || !Number.isInteger(uv) || uv===0 || (uv>0 ? uv>uvs : -uv>uvs)) invalidUvCorners++;
      }
      faces++;
    }
  }
  return {vertices,uvs,faces,missingUvCorners,invalidUvCorners,readyForTexturedPreview:faces>0 && missingUvCorners===0 && invalidUvCorners===0};
}
if (process.argv[1] && import.meta.url===new URL(`file://${process.argv[1]}`).href) {
  assert.ok(process.argv.length>2,'Usage: node tools/audit-obj-uv.mjs path/to/model.obj');
  let failures=0;
  for (const path of process.argv.slice(2)) {
    const result=auditObjUv(readFileSync(path,'utf8'));
    console.log(JSON.stringify({path,...result}));
    if (!result.readyForTexturedPreview) failures++;
  }
  if (failures) process.exitCode=1;
}
