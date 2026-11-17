import { test } from 'node:test';
import { strict as assert } from 'node:assert';
import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { auditOrphans } from './check-unity-orphan-meta.mjs';
function fixture(fn) { const dir=mkdtempSync(join(tmpdir(),'unity-meta-')); try { fn(dir); } finally { rmSync(dir,{recursive:true,force:true}); } }
test('valid asset and directory sidecars',()=>fixture(d=>{mkdirSync(join(d,'Folder'));writeFileSync(join(d,'Folder.meta'),'');writeFileSync(join(d,'Folder','A.obj'),'');writeFileSync(join(d,'Folder','A.obj.meta'),'');assert.deepEqual(auditOrphans(d),[]);}));
test('orphaned sidecar is detected',()=>fixture(d=>{writeFileSync(join(d,'missing.png.meta'),'');assert.deepEqual(auditOrphans(d),['missing.png.meta']);}));
test('double meta is orphan unless matching .meta asset exists',()=>fixture(d=>{writeFileSync(join(d,'x.meta.meta'),'');assert.deepEqual(auditOrphans(d),['x.meta.meta']);}));
test('empty directory is valid',()=>fixture(d=>assert.deepEqual(auditOrphans(d),[])));
