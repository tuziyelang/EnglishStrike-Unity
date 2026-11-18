import assert from 'node:assert/strict';
import { inspectPng } from './verify-roof-png.mjs';
function fixture(color=6, width=1024, height=1024) {
 const b=Buffer.alloc(33); Buffer.from([137,80,78,71,13,10,26,10]).copy(b); b.writeUInt32BE(13,8); b.write('IHDR',12); b.writeUInt32BE(width,16); b.writeUInt32BE(height,20); b[24]=8; b[25]=color; return b;
}
assert.deepEqual(inspectPng(fixture()), {width:1024,height:1024,channels:4});
assert.equal(inspectPng(fixture(2)).channels,3);
assert.throws(()=>inspectPng(Buffer.alloc(33)),/signature/);
assert.throws(()=>inspectPng(fixture(6,0)),/dimensions/);
assert.throws(()=>inspectPng(fixture(6,20000)),/dimensions/);
assert.throws(()=>inspectPng(fixture(0)),/8-bit RGB/);
console.log('PASS: six PNG header fixtures');
