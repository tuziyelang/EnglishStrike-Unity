#!/usr/bin/env node
// Read-only gate: Unity .meta sidecars must have an existing asset or folder.
import { readdirSync, existsSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
export function auditOrphans(root) {
  const orphaned=[];
  function walk(dir) {
    for (const entry of readdirSync(dir,{withFileTypes:true})) {
      if (['.git','Library','Temp','obj'].includes(entry.name)) continue;
      const path=join(dir,entry.name);
      if (entry.isDirectory()) { walk(path); continue; }
      if (!entry.isFile() || !entry.name.endsWith('.meta')) continue;
      const asset=path.slice(0,-5);
      if (!existsSync(asset)) orphaned.push(relative(root,path).replaceAll('\\','/'));
    }
  }
  walk(root);
  return orphaned.sort();
}
if (process.argv[1] && import.meta.url===pathToFileURL(resolve(process.argv[1])).href) {
  const root=resolve(process.argv[2]||'Assets');
  const orphaned=auditOrphans(root);
  console.log(JSON.stringify({orphaned},null,2));
  if (orphaned.length) process.exitCode=1;
}
