#!/usr/bin/env node
// Static gate: the offline viewer must not depend on remote or local auxiliary assets.
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import assert from 'node:assert/strict';

export function audit(html) {
  const errors = [];
  const withoutComments = html.replace(/<!--[\s\S]*?-->/g, '');
  const checks = [
    [/<(?:script|img|iframe|audio|video|source|link|embed|object)\b[^>]*\b(?:src|href|data)\s*=\s*(?:"[^"]+"|'[^']+'|[^\s>]+)/gi, 'external HTML asset'],
    [/\burl\s*\(\s*(?!['"]?data:)[^)]+\)/gi, 'CSS URL asset'],
    [/\b(?:fetch|importScripts|WebSocket|EventSource)\s*\(/g, 'network-capable API'],
    [/\bimport\s*\(/g, 'dynamic import'],
    [/\bnew\s+(?:Worker|SharedWorker)\s*\(/g, 'worker asset'],
    [/<script\b[^>]*\btype\s*=\s*['"]module['"]/gi, 'module script'],
    [/@import\b/gi, 'CSS import'],
  ];
  for (const [pattern, reason] of checks) {
    for (const match of withoutComments.matchAll(pattern)) errors.push(`${reason}: ${match[0].slice(0, 100)}`);
  }
  return errors;
}

if (process.argv.includes('--self-test')) {
  assert.deepEqual(audit('<html><style>body{color:red}</style><script>const a=1</script></html>'), []);
  for (const fragment of ['<script src="x.js"></script>', '<img src="x.png">', '<link href="a.css">', '<style>body{background:url(a.png)}</style>', '<script>fetch("x")</script>', '<script>import("x")</script>', '<style>@import "x.css"</style>']) {
    assert.ok(audit(fragment).length, `missed: ${fragment}`);
  }
  console.log('Offline asset gate self-tests passed');
} else {
  const path = join(dirname(fileURLToPath(import.meta.url)), 'offline-obj-viewer.html');
  const errors = audit(readFileSync(path, 'utf8'));
  if (errors.length) {
    console.error(errors.join('\n'));
    process.exitCode = 1;
  } else console.log('Offline viewer has no statically detected external asset dependencies');
}
