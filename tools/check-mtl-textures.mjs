#!/usr/bin/env node
import fs from 'node:fs';
import path from 'node:path';
import {pathToFileURL} from 'node:url';
const keys=new Set(['map_Ka','map_Kd','map_Ks','map_Ke','map_Ns','map_d','map_bump','bump','disp','decal','norm','refl']);
const args={'-blendu':1,'-blendv':1,'-boost':1,'-mm':2,'-o':3,'-s':3,'-t':3,'-texres':1,'-clamp':1,'-bm':1,'-imfchan':1,'-type':1,'-cc':1};
export function textureReference(line){
 const t=line.trim().split(/\s+/);if(!keys.has(t[0]))return null;
 let i=1;while(i<t.length&&t[i].startsWith('-')){
  const opt=t[i++],n=args[opt];if(n===undefined)return {error:'unknown option '+opt};
  if(['-o','-s','-t'].includes(opt)){let j=0;while(j<n&&i<t.length&&/^[-+]?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?$/.test(t[i])){i++;j++;}if(!j)return {error:'missing numeric option argument'};}
  else {if(i+n>t.length)return {error:'missing option argument'};i+=n;}
 }
 const name=t.slice(i).join(' ');return name?{name}:{error:'missing texture filename'};
}
export function auditMtl(file){
 const root=path.dirname(path.resolve(file)),errors=[];
 fs.readFileSync(file,'utf8').split(/\r?\n/).forEach((line,j)=>{
  if(!line.trim()||line.trim().startsWith('#'))return;
  const ref=textureReference(line);if(!ref)return;
  if(ref.error){errors.push(file+':'+(j+1)+': '+ref.error);return;}
  const target=path.resolve(root,ref.name);
  if(!target.startsWith(root+path.sep)&&target!==root)errors.push(file+':'+(j+1)+': texture escapes asset directory: '+ref.name);
  else if(!fs.existsSync(target))errors.push(file+':'+(j+1)+': missing texture: '+ref.name);
  else {
   const realRoot=fs.realpathSync(root),realTarget=fs.realpathSync(target);
   if(!realTarget.startsWith(realRoot+path.sep))errors.push(file+':'+(j+1)+': texture symlink escapes asset directory: '+ref.name);
   else if(!fs.statSync(realTarget).isFile())errors.push(file+':'+(j+1)+': texture is not a file: '+ref.name);
  }
 });return errors;
}
function walk(dir){let out=[];for(const e of fs.readdirSync(dir,{withFileTypes:true})){const p=path.join(dir,e.name);if(e.isSymbolicLink())continue;if(e.isDirectory())out.push(...walk(p));else if(e.isFile()&&e.name.toLowerCase().endsWith('.mtl'))out.push(p);}return out;}
if(process.argv[1]&&import.meta.url===pathToFileURL(path.resolve(process.argv[1])).href){
 const root=process.argv[2]||'Assets';if(!fs.existsSync(root)){console.error('Missing directory: '+root);process.exitCode=2;}
 else {const files=walk(root),errors=files.flatMap(auditMtl);console.log('MTL files checked: '+files.length+'; invalid references: '+errors.length);errors.forEach(e=>console.error(e));if(errors.length)process.exitCode=1;}
}
