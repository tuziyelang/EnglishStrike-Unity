import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';

// Read-only integrity check for the IHDR chunk of existing Wuhan roof PNGs.
// Does not decode IDAT, validate all PNG chunks, or prove rendered quality.
export function crc32(data) {
  let crc = 0xffffffff;
  for (const byte of data) {
    crc ^= byte;
    for (let i = 0; i < 8; i++) {
      crc = (crc >>> 1) ^ ((crc & 1) ? 0xedb88320 : 0);
    }
  }
  return (crc ^ 0xffffffff) >>> 0;
}
export function verifyIhdrCrc(data) {
  const signature = Buffer.from([137,80,78,71,13,10,26,10]);
  if (data.length < 33 || !data.subarray(0,8).equals(signature)) throw Error('invalid PNG signature');
  if (data.readUInt32BE(8) !== 13 || data.toString('ascii',12,16) !== 'IHDR') throw Error('invalid IHDR chunk');
  if (data.readUInt32BE(29) !== crc32(data.subarray(12,29))) throw Error('IHDR CRC mismatch');
  return true;
}
function fixture() {
  const b = Buffer.alloc(33);
  Buffer.from([137,80,78,71,13,10,26,10]).copy(b);
  b.writeUInt32BE(13,8);
  b.write('IHDR',12);
  b.writeUInt32BE(128,16);
  b.writeUInt32BE(128,20);
  b[24] = 8;
  b[25] = 6;
  b.writeUInt32BE(crc32(b.subarray(12,29)),29);
  return b;
}
export function selfTest() {
  const good = fixture();
  assert.equal(verifyIhdrCrc(good), true);
  const changedData = Buffer.from(good); changedData[20] ^= 1;
  assert.throws(() => verifyIhdrCrc(changedData), /CRC mismatch/);
  const changedCrc = Buffer.from(good); changedCrc[32] ^= 1;
  assert.throws(() => verifyIhdrCrc(changedCrc), /CRC mismatch/);
  assert.throws(() => verifyIhdrCrc(good.subarray(0,30)), /signature/);
  console.log('PASS: 4 PNG IHDR CRC fixtures');
}
function audit(dir) {
  let failed = 0;
  for (const material of ['glaze','lacquer','timber']) {
    for (const channel of ['BaseColor','Normal','MetallicSmoothness']) {
      const file = path.join(dir, material + '_' + channel + '.png');
      try { verifyIhdrCrc(fs.readFileSync(file)); console.log('PASS ' + file); }
      catch (e) { failed++; console.error('FAIL ' + file + ': ' + e.message); }
    }
  }
  return failed;
}
if (process.argv[1] && path.resolve(process.argv[1]) === path.resolve(new URL(import.meta.url).pathname)) {
  selfTest();
  if (process.argv[2]) process.exitCode = audit(process.argv[2]) ? 1 : 0;
}
