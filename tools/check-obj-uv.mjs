#!/usr/bin/env node
// Standalone OBJ UV readiness gate; no Unity Editor or paid service required.
import fs from 'node:fs';
const file = process.argv[2];
if (!file) { console.error('Usage: node check-obj-uv.mjs model.obj'); process.exit(2); }
const text = fs.readFileSync(file, 'utf8');
let vertices=0, uvs=0, normals=0, faces=0, corners=0, missingUV=0, missingNormal=0, invalidUV=0;
for (const raw of text.split(/\r?\n/)) {
  const s=raw.trim(); if(!s || s.startsWith('#'))continue;
  const a=s.split(/\s+/);
  if(a[0]==='v')vertices++;
  else if(a[0]==='vt')uvs++;
  else if(a[0]==='vn')normals++;
  else if(a[0]==='f') {
    faces++;
    for(const token of a.slice(1)) {
      corners++;
      const parts=token.split('/');
      if(!parts[1])missingUV++;
      else {const n=Number(parts[1]); if(!Number.isInteger(n)||n===0||(n>0?n>uvs:-n>uvs))invalidUV++;}
      if(!parts[2])missingNormal++;
    }
  }
}
const report={file,vertices,uvs,normals,faces,corners,missingUV,missingNormal,invalidUV,uvReady:faces>0&&missingUV===0&&invalidUV===0};
console.log(JSON.stringify(report,null,2));
if(!report.uvReady)process.exitCode=1;
