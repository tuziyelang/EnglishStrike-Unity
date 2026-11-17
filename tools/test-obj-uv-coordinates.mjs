#!/usr/bin/env node
// Offline regression fixtures for the OBJ UV readiness gate.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
const dir=mkdtempSync(join(tmpdir(),'obj-uv-gate-'));
const model=join(dir,'fixture.obj');
const prefix='v 0 0 0\nv 1 0 0\nv 0 1 0\n';
const suffix='f 1/1 2/2 3/3\n';
const cases=[
 ['valid 2D','vt 0 0\nvt 1 0\nvt 0 1\n',true],
 ['valid 3D','vt 0 0 0\nvt 1 0 0\nvt 0 1 0\n',true],
 ['NaN','vt NaN 0\nvt 1 0\nvt 0 1\n',false],
 ['Infinity','vt Infinity 0\nvt 1 0\nvt 0 1\n',false],
 ['float32 overflow','vt 1e39 0\nvt 1 0\nvt 0 1\n',false],
 ['missing V','vt 0\nvt 1 0\nvt 0 1\n',false]
];
try{
 for(const [name,uv,expected] of cases){
  writeFileSync(model,prefix+uv+suffix);
  const run=spawnSync(process.execPath,[new URL('./check-obj-uv.mjs',import.meta.url).pathname,model],{encoding:'utf8'});
  assert.equal(run.error,undefined,name);
  const report=JSON.parse(run.stdout);
  assert.equal(report.uvReady,expected,name);
  assert.equal(run.status,expected?0:1,name);
  console.log('PASS',name);
 }
}finally{rmSync(dir,{recursive:true,force:true});}
