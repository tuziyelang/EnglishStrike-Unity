import test from 'node:test';
import assert from 'node:assert/strict';
import {audit} from './audit-mtl-physical-values.mjs';
test('valid material',()=>assert.deepEqual(audit('newmtl metal\nKd 0.2 0.3 1\nNs 500\nillum 2').issues,[]));
test('rejects nonfinite and out-of-range values',()=>assert.equal(audit('newmtl m\nKd NaN 0 0\nNs 1001\nd -1').issues.length,3));
test('rejects duplicate material names',()=>assert.equal(audit('newmtl x\nnewmtl x').issues.length,1));
test('rejects missing materials',()=>assert.equal(audit('Kd 0 0 0').issues.length,2));
