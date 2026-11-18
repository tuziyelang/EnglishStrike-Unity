import test from 'node:test';
import assert from 'node:assert/strict';
import {audit} from './audit-mtl-physical-values.mjs';
test('valid material',()=>assert.deepEqual(audit('newmtl metal\nKd 0.2 0.3 1\nNs 500\nillum 2').issues,[]));
test('rejects nonfinite and out-of-range values',()=>assert.equal(audit('newmtl m\nKd NaN 0 0\nNs 1001\nd -1').issues.length,3));
test('rejects duplicate material names',()=>assert.equal(audit('newmtl x\nnewmtl x').issues.length,1));
test('rejects missing materials',()=>assert.equal(audit('Kd 0 0 0').issues.length,2));

test('rejects JavaScript-only numeric spellings in MTL',()=>{
 for(const token of ['0x10','0b10','0o10','1_0','Infinity','NaN']){
  assert.equal(audit(`newmtl m\nNs ${token}`).issues.length,1,token);
 }
});
test('accepts decimal and scientific notation',()=>{
 for(const token of ['0','+0.5','1.','1e-3','.5']){
  assert.deepEqual(audit(`newmtl m\nNs ${token}`).issues,[],token);
 }
});
