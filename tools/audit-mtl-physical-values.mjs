#!/usr/bin/env node
// Static Wavefront MTL value gate; NOT a PBR or Unity visual validation.
import fs from 'node:fs';
const ranges={Ka:[3,0,1],Kd:[3,0,1],Ks:[3,0,1],Ke:[3,0,1],Tf:[3,0,1],Ns:[1,0,1000],Ni:[1,0.001,10],d:[1,0,1],Tr:[1,0,1],illum:[1,0,10],Pr:[1,0,1],Pm:[1,0,1],Ps:[1,0,1],Pc:[1,0,1],Pcr:[1,0,1],aniso:[1,0,1],anisor:[1,0,1]};
const decimal=/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/;
export function audit(text,name='<memory>'){
 const issues=[];let material='';let count=0;const seen=new Set();
 for(const [i,raw] of text.split(/\r?\n/).entries()){
  const line=raw.split('#')[0].trim();if(!line)continue;
  const [key,...args]=line.split(/\s+/);
  if(key==='newmtl'){material=args.join(' ');count++;if(!material)issues.push(`${name}:${i+1}: empty newmtl`);else if(seen.has(material))issues.push(`${name}:${i+1}: duplicate material ${material}`);seen.add(material);continue;}
  if(!(key in ranges))continue;
  const [n,min,max]=ranges[key];
  if(!material)issues.push(`${name}:${i+1}: ${key} before newmtl`);
  if(args.length!==n||args.some(v=>!decimal.test(v)||!Number.isFinite(Number(v))||Number(v)<min||Number(v)>max||(key==='illum'&&!Number.isInteger(Number(v)))))issues.push(`${name}:${i+1}: invalid ${key} (${args.join(' ')})`);
 }
 if(count===0)issues.push(`${name}: no materials`);
 return {name,materials:count,issues};
}
if(process.argv[1]&&import.meta.url===new URL(`file://${process.argv[1]}`).href){
 const files=process.argv.slice(2);if(!files.length){console.error('Usage: node audit-mtl-physical-values.mjs file.mtl [...]');process.exitCode=2;}
 for(const f of files){const r=audit(fs.readFileSync(f,'utf8'),f);console.log(`${f}: ${r.materials} materials; ${r.issues.length} issues`);r.issues.forEach(x=>console.error(x));if(r.issues.length)process.exitCode=1;}
}