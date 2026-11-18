import {test} from 'node:test';import {strict as assert} from 'node:assert';import {crc32,inspectPng} from './audit-png-chunks.mjs';
const sig=Buffer.from([137,80,78,71,13,10,26,10]);function chunk(t,b=Buffer.alloc(0)){const len=Buffer.alloc(4);len.writeUInt32BE(b.length);const body=Buffer.concat([Buffer.from(t),b]);const crc=Buffer.alloc(4);crc.writeUInt32BE(crc32(body));return Buffer.concat([len,body,crc]);}
function png(){const h=Buffer.alloc(13);h.writeUInt32BE(1,0);h.writeUInt32BE(1,4);h[8]=8;h[9]=6;return Buffer.concat([sig,chunk('IHDR',h),chunk('IDAT',Buffer.from([1,2])),chunk('IEND')]);}
test('valid PNG chunks',()=>assert.equal(inspectPng(png()).chunks,3));
test('corrupted IDAT CRC',()=>{const p=png();p[42]^=1;assert.throws(()=>inspectPng(p),/CRC mismatch/);});
test('truncated chunk',()=>assert.throws(()=>inspectPng(png().subarray(0,-2)),/truncated/));
test('trailing data',()=>assert.throws(()=>inspectPng(Buffer.concat([png(),Buffer.from([1])])),/trailing/));
test('missing IDAT',()=>{const p=png();assert.throws(()=>inspectPng(Buffer.concat([p.subarray(0,33),chunk('IEND')])),/missing IDAT/);});
