#!/usr/bin/env node
// Read-only OBJ normal corner preflight. Not Unity import or a visual quality test.
import {readFileSync} from 'node:fs';
export function auditObjNormals(source) {
 let normals=0, faces=0, missingNormalCorners=0, invalidNormalCorners=0;
 for (const [index, raw] of source.split(/\r?\n/).entries()) {
  const line=raw.split('#',1)[0].trim();
  if (/^vn\s/.test(line)) {
   const values=line.split(/\s+/).slice(1);
   if (values.length!==3 || values.some(v=>v==='' || !Number.isFinite(Number(v)))) throw Error(`line ${index+1}: invalid normal vector`);
   const [x,y,z]=values.map(Number);
   if (x*x+y*y+z*z===0) throw Error(`line ${index+1}: zero normal vector`);
   normals++;
  } else if (/^f\s/.test(line)) {
   const corners=line.split(/\s+/).slice(1);
   if(corners.length<3) throw Error(`line ${index+1}: face has fewer than 3 corners`);
   for(const corner of corners) {
    const parts=corner.split('/');
    if(parts.length>3 || !parts[0]) throw Error(`line ${index+1}: invalid face corner`);
    if(parts.length<3 || parts[2]==='') {missingNormalCorners++;continue;}
    const token=parts[2];
    if(!/^[+-]?\d+$/.test(token)) {invalidNormalCorners++;continue;}
    const n=Number(token);
    if(!Number.isSafeInteger(n) || n===0 || (n>0?n>normals:-n>normals)) invalidNormalCorners++;
   }
   faces++;
  }
 }
 return {normals,faces,missingNormalCorners,invalidNormalCorners,readyForNormalPreview:faces>0 && missingNormalCorners===0 && invalidNormalCorners===0};
}
if (process.argv[1] && import.meta.url===new URL('file://'+process.argv[1]).href) {
 let failed=false;
 for(const path of process.argv.slice(2)) {
  try {
   const result=auditObjNormals(readFileSync(path,'utf8'));
   console.log(JSON.stringify({path,...result}));
   if(!result.readyForNormalPreview) failed=true;
  } catch(error) {console.error(path+': '+error.message);failed=true;}
 }
 if(!process.argv[2] || failed) process.exitCode=1;
}
