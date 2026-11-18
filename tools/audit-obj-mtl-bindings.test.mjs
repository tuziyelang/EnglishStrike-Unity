import test from 'node:test';
import assert from 'node:assert/strict';
import {auditBindings} from './audit-obj-mtl-bindings.mjs';
test('valid references',()=>assert.deepEqual(auditBindings('mtllib a.mtl\nusemtl Steel\nf 1 2 3',{'a.mtl':'newmtl Steel\nKd 1 1 1'}).errors,[]));
test('detects missing materials',()=>assert.deepEqual(auditBindings('usemtl Missing',{'a.mtl':'newmtl Steel'}).errors,['undefined material: Missing']));
test('supports material names with spaces',()=>assert.deepEqual(auditBindings('usemtl brushed steel',{'a.mtl':'newmtl brushed steel'}).errors,[]));
test('ignores comments and repeated use',()=>assert.deepEqual(auditBindings('usemtl A # note\nusemtl A',{'a.mtl':'newmtl A # note'}).errors,[]));
test('accepts OBJ without material use',()=>assert.deepEqual(auditBindings('v 0 0 0',{}).errors,[]));