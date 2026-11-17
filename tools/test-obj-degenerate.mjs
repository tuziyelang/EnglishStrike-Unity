#!/usr/bin/env node
import {spawnSync} from 'node:child_process';
import {mkdtempSync,writeFileSync,rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import assert from 'node:assert/strict';
const dir=mkdtempSync(join(tmpdir(),'obj-uv-degenerate-'));
const header='v 0 0 0\nv 1 0 0\nv 0 1 0\nvt 0 0\nvt 1 0\nvt 0 1\n';
const cases=[['valid triangle','f 1/1 2/2 3/3',true,0],['repeated position','f 1/1 2/2 1/3',false,1],['mixed positive and relative index','f 1/1 2/2 -3/3',false,1],['valid negative indices','f -3/1 -2/2 -1/3',true,0],['repeated quad position','f 1/1 2/2 3/3 2/2',false,1]];
try{for(let i=0;i<cases.length;i++){const [name,face,ready,count]=cases[i];const file=join(dir,`case${i}.obj`);writeFileSync(file,header+face+'\n');const result=spawnSync(process.execPath,[new URL('./check-obj-uv.mjs',import.meta.url).pathname,file],{encoding:'utf8'});assert.equal(result.status,ready?0:1,name);const data=JSON.parse(result.stdout);assert.equal(data.uvReady,ready,name);assert.equal(data.degenerateFaces,count,name);console.log('PASS',name);}}finally{rmSync(dir,{recursive:true,force:true});}
