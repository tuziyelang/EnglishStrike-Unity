import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const source = readFileSync(new URL('../Assets/EnglishStrike/Editor/MaulPbrArtImporter.cs', import.meta.url), 'utf8');
const guard = 'if (n > ArchiveBytes - bytes)';
const write = 'output.Write(buffer, 0, n);';
assert.equal(source.split(guard).length, 2, 'exactly one size guard');
const guardAt = source.indexOf(guard);
const writeAt = source.indexOf(write);
assert(guardAt >= 0 && guardAt < writeAt, 'guard before disk write');
assert(source.includes('FileDigest(temporary) != ArchiveSha256'), 'SHA pin retained');
assert(source.includes('if (File.Exists(temporary)) File.Delete(temporary);'), 'partial file cleanup retained');

function wouldReject(bytes, n, limit) { return n > limit - bytes; }
assert.equal(wouldReject(99, 1, 100), false);
assert.equal(wouldReject(99, 2, 100), true);
assert.equal(wouldReject(100, 1, 100), true);
assert.equal(wouldReject(0, 100, 100), false);
console.log('Maul archive byte-limit regression checks: PASS');
