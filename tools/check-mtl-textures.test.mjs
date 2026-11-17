import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {textureReference,auditMtl} from './check-mtl-textures.mjs';
test('basic and bump maps',()=>{assert.deepEqual(textureReference('map_Kd paint.png'),{name:'paint.png'});assert.deepEqual(textureReference('bump -bm 0.2 normal map.png'),{name:'normal map.png'});});
test('UV transform options',()=>assert.deepEqual(textureReference('map_Kd -s 1 1 -o 0 0 albedo.png'),{name:'albedo.png'}));
test('unknown option fails closed',()=>assert.match(textureReference('map_Kd -unknown file.png').error,/unknown/));
test('missing and traversal references',()=>{const d=fs.mkdtempSync(path.join(os.tmpdir(),'mtl-audit-'));try{fs.writeFileSync(path.join(d,'a.mtl'),'newmtl mat\nmap_Kd good.png\nmap_bump missing.png\nmap_Ks ../outside.png\n');fs.writeFileSync(path.join(d,'good.png'),'test');const e=auditMtl(path.join(d,'a.mtl'));assert.equal(e.length,2);assert.match(e[0],/missing texture/);assert.match(e[1],/escapes/);}finally{fs.rmSync(d,{recursive:true,force:true});}});

test('reject texture symlink escaping asset directory',()=>{
 const d=fs.mkdtempSync(path.join(os.tmpdir(),'mtl-link-'));
 try {
  const assets=path.join(d,'assets');fs.mkdirSync(assets);
  fs.writeFileSync(path.join(d,'outside.png'),'x');
  fs.writeFileSync(path.join(assets,'inside.png'),'x');
  fs.symlinkSync(path.join(d,'outside.png'),path.join(assets,'outside-link.png'));
  fs.symlinkSync(path.join(assets,'inside.png'),path.join(assets,'inside-link.png'));
  fs.writeFileSync(path.join(assets,'a.mtl'),'map_Kd outside-link.png\nmap_Ks inside-link.png\n');
  const errors=auditMtl(path.join(assets,'a.mtl'));
  assert.equal(errors.length,1);assert.match(errors[0],/symlink escapes/);
 } finally {fs.rmSync(d,{recursive:true,force:true});}
});
