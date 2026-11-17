import { test } from 'node:test';
import { strict as assert } from 'node:assert';
import { mkdtempSync, mkdirSync, writeFileSync, symlinkSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { auditMissingMeta } from './check-unity-missing-meta.mjs';
function fixture(fn) {
  const root = mkdtempSync(join(tmpdir(), 'unity-meta-'));
  try { fn(root); } finally { rmSync(root, { recursive: true, force: true }); }
}
test('paired file and folder sidecars pass', () => fixture(root => {
  mkdirSync(join(root, 'Art'));
  writeFileSync(join(root, 'Art.meta'), 'guid: 123');
  writeFileSync(join(root, 'Art', 'a.png'), 'x');
  writeFileSync(join(root, 'Art', 'a.png.meta'), 'guid: 456');
  assert.deepEqual(auditMissingMeta(root), []);
}));
test('missing sidecars include directories and assets', () => fixture(root => {
  mkdirSync(join(root, 'Art'));
  writeFileSync(join(root, 'Art', 'a.obj'), 'v 0 0 0');
  assert.deepEqual(auditMissingMeta(root), ['Art', 'Art/a.obj']);
}));
test('ignore generated directories and meta sidecars', () => fixture(root => {
  mkdirSync(join(root, 'Library'));
  writeFileSync(join(root, 'Library', 'cache'), 'x');
  writeFileSync(join(root, 'orphan.meta'), 'x');
  assert.deepEqual(auditMissingMeta(root), []);
}));
test('do not traverse symlink', () => fixture(root => {
  mkdirSync(join(root, 'real'));
  writeFileSync(join(root, 'real.meta'), 'x');
  symlinkSync(join(root, 'real'), join(root, 'alias'));
  assert.deepEqual(auditMissingMeta(root), []);
}));
