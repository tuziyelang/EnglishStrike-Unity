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

test('reject symlink to texture outside MTL directory',()=>{const d=fs.mkdtempSync(path.join(os.tmpdir(),'mtl-link-'));try{const a=path.join(d,'assets');fs.mkdirSync(a);fs.writeFileSync(path.join(d,'outside.png'),'pixels');fs.symlinkSync(path.join(d,'outside.png'),path.join(a,'linked.png'));fs.writeFileSync(path.join(a,'a.mtl'),'map_Kd linked.png\n');const errors=auditMtl(path.join(a,'a.mtl'));assert.equal(errors.length,1);assert.match(errors[0],/symlink/);}finally{fs.rmSync(d,{recursive:true,force:true});}});
