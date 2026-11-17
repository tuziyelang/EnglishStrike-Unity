#!/usr/bin/env node
import {spawnSync} from 'node:child_process';
import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import assert from 'node:assert/strict';
const dir=mkdtempSync(join(tmpdir(),'es-normals-'));
const base='v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\n';
try {
 const cases=[['valid','vn 0 0 1',true],['zero','vn 0 0 0',false],['nan','vn NaN 0 1',false],['infinity','vn Infinity 0 1',false],['short','vn 0 1',false],['extra','vn 0 0 1 2',false],['huge','vn 1e400 0 1',false],['scientific','vn 0 0 1e-3',true]];
 for(const [name,normal,valid] of cases){
  const file=join(dir,name+'.obj');writeFileSync(file,base+normal+'\nf 1/1/1 2/2/1 3/3/1\n');
  const p=spawnSync(process.execPath,[new URL('./check-obj-uv.mjs',import.meta.url).pathname,file],{encoding:'utf8'});
  assert.equal(p.status,valid?0:1,name);assert.equal(JSON.parse(p.stdout).normalReady,valid,name);
 }
 const file=join(dir,'missing.obj');writeFileSync(file,base+'f 1/1 2/2 3/3\n');
 const p=spawnSync(process.execPath,[new URL('./check-obj-uv.mjs',import.meta.url).pathname,file],{encoding:'utf8'});
 assert.equal(p.status,0);assert.equal(JSON.parse(p.stdout).normalReady,false);
 console.log('9 normal readiness fixtures passed');
}finally{rmSync(dir,{recursive:true,force:true});}
