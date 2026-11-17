#!/usr/bin/env node
// Offline OBJ UV readiness gate; does not validate rendering or Unity import.
import fs from 'node:fs';
const file=process.argv[2];
if(!file){console.error('Usage: node check-obj-uv.mjs model.obj');process.exit(2);}
const text=fs.readFileSync(file,'utf8');
let vertices=0,uvs=0,normals=0,faces=0,corners=0,missingUV=0,missingNormal=0,invalidUV=0,invalidNormal=0,invalidVertex=0,malformedFaces=0,invalidUVCoordinates=0,invalidVertexCoordinates=0,invalidNormalCoordinates=0,degenerateFaces=0;
const validIndex=(raw,count)=>/^[-+]?\d+$/.test(raw??'')&&(()=>{const n=Number(raw);return Number.isSafeInteger(n)&&n!==0&&(n>0?n<=count:-n<=count);})();
const resolveIndex=(raw,count)=>{const n=Number(raw);return n>0?n:count+n+1;};
const finiteFloat=(v)=>/^[+-]?(?:(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)$/.test(v??'')&&Number.isFinite(Number(v))&&Math.abs(Number(v))<=3.4028234663852886e38;
const finiteUV=(components)=>components.length>=2&&components.length<=3&&components.every(finiteFloat);
// OBJ positions require xyz; optional homogeneous w must also be finite.
const finiteVertex=(components)=>components.length>=3&&components.length<=4&&components.every(finiteFloat);
const finiteNormal=(components)=>components.length===3&&components.every(finiteFloat)&&components.some(v=>Number(v)!==0);
for(const raw of text.split(/\r?\n/)){
 const s=raw.split('#',1)[0].trim();if(!s)continue;
 const a=s.split(/\s+/);
 if(a[0]==='v'){vertices++;if(!finiteVertex(a.slice(1)))invalidVertexCoordinates++;}
 else if(a[0]==='vt'){uvs++;if(!finiteUV(a.slice(1)))invalidUVCoordinates++;}
 else if(a[0]==='vn'){normals++;if(!finiteNormal(a.slice(1)))invalidNormalCoordinates++;}
 else if(a[0]==='f'){
  faces++;if(a.length<4)malformedFaces++;
  const faceVertices=[];
  for(const token of a.slice(1)){
   corners++;const parts=token.split('/');
   if(parts.length>3||!validIndex(parts[0],vertices))invalidVertex++;
   else faceVertices.push(resolveIndex(parts[0],vertices));
   if(!parts[1])missingUV++;else if(!validIndex(parts[1],uvs))invalidUV++;
   if(!parts[2])missingNormal++;else if(!validIndex(parts[2],normals))invalidNormal++;
  }
  if(faceVertices.length===a.length-1&&new Set(faceVertices).size!==faceVertices.length)degenerateFaces++;
 }
}
const uvReady=faces>0&&malformedFaces===0&&invalidVertex===0&&invalidVertexCoordinates===0&&missingUV===0&&invalidUV===0&&invalidUVCoordinates===0&&degenerateFaces===0;
const normalReady=uvReady&&missingNormal===0&&invalidNormal===0&&invalidNormalCoordinates===0;
console.log(JSON.stringify({file,vertices,uvs,normals,faces,corners,missingUV,missingNormal,invalidUV,invalidNormal,invalidVertex,malformedFaces,invalidUVCoordinates,invalidVertexCoordinates,degenerateFaces,invalidNormalCoordinates,uvReady,normalReady},null,2));
if(!uvReady||invalidNormal>0||invalidNormalCoordinates>0)process.exitCode=1;
