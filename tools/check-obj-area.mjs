#!/usr/bin/env node
// Geometry integrity check only; not a renderer or Unity import test.
import fs from 'node:fs';
const file=process.argv[2];
if(!file){console.error('Usage: node check-obj-area.mjs model.obj');process.exit(2);}
const vertices=[];let faces=0,triangles=0,zeroArea=0,invalid=0;
for(const raw of fs.readFileSync(file,'utf8').split(/\r?\n/)){
 const a=raw.split('#',1)[0].trim().split(/\s+/);
 if(a[0]==='v'){
  const p=a.slice(1,4).map(Number);
  vertices.push(p.length===3&&p.every(Number.isFinite)?p:null);
 }else if(a[0]==='f'){
  faces++;const ids=a.slice(1).map(t=>t.split('/')[0]).map(t=>{
   if(!/^[+-]?\d+$/.test(t))return -1;
   const n=Number(t);return Number.isSafeInteger(n)&&n!==0?(n>0?n-1:vertices.length+n):-1;
  });
  if(ids.length<3||ids.some(i=>i<0||i>=vertices.length||!vertices[i])){invalid++;continue;}
  for(let k=1;k<ids.length-1;k++){
   triangles++;const [a,b,c]=[ids[0],ids[k],ids[k+1]].map(i=>vertices[i]);
   const u=b.map((x,i)=>x-a[i]),v=c.map((x,i)=>x-a[i]);
   const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
   const scale=Math.max(...u.map(Math.abs),...v.map(Math.abs));
   if(scale===0||Math.hypot(...cross.map(x=>x/scale/scale))<=1e-12)zeroArea++;
  }
 }
}
console.log(JSON.stringify({file,vertices:vertices.length,faces,triangles,zeroArea,invalid},null,2));
if(!faces||invalid||zeroArea)process.exitCode=1;
