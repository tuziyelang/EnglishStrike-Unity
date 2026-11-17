import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
const dir=fs.mkdtempSync(path.join(os.tmpdir(),'obj-vertex-gate-'));
const base=['v 0 0 0','v 1 0 0','v 0 1 0','vt 0 0','vt 1 0','vt 0 1','f 1/1 2/2 3/3'];
try{
 for(const [name,vertex,ready] of [
  ['valid','v 0 0 0',true],['valid-w','v 0 0 0 1',true],
  ['missing-z','v 0 0',false],['nan','v NaN 0 0',false],
  ['infinity','v 0 Infinity 0',false],['float-overflow','v 0 0 1e100',false],
  ['extra-components','v 0 0 0 1 2',false],['valid-negative','v -1.5 0 0',true]
 ]){
  const f=path.join(dir,name+'.obj');fs.writeFileSync(f,[vertex,...base.slice(1)].join('\n'));
  const run=spawnSync(process.execPath,[new URL('./check-obj-uv.mjs',import.meta.url).pathname,f],{encoding:'utf8'});
  assert.equal(run.status,ready?0:1,name+' '+run.stderr);
  const data=JSON.parse(run.stdout);assert.equal(data.uvReady,ready,name);
  assert.equal(data.invalidVertexCoordinates,ready?0:1,name);
 }
 console.log('8 vertex coordinate regression cases passed');
}finally{fs.rmSync(dir,{recursive:true,force:true});}
