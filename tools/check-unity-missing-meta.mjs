#!/usr/bin/env node
// Read-only Unity asset sidecar audit; excludes generated and VCS directories.
import { readdirSync, existsSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const excluded = new Set(['.git', 'Library', 'Temp', 'obj', '.vs', 'Logs']);
export function auditMissingMeta(root) {
  const missing = [];
  function walk(dir) {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      if (excluded.has(entry.name) || entry.name.endsWith('.meta')) continue;
      const path = join(dir, entry.name);
      // Do not traverse links: linked external directories can escape project scope.
      if (entry.isSymbolicLink()) continue;
      if (!entry.isDirectory() && !entry.isFile()) continue;
      if (!existsSync(path + '.meta')) missing.push(relative(root, path).replaceAll('\\', '/'));
      if (entry.isDirectory()) walk(path);
    }
  }
  walk(root);
  return missing.sort();
}
if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  const root = resolve(process.argv[2] || 'Assets');
  const missing = auditMissingMeta(root);
  console.log(JSON.stringify({ missing }, null, 2));
  if (missing.length) process.exitCode = 1;
}
