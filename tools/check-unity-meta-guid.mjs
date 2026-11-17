#!/usr/bin/env node
// Read-only Unity .meta GUID integrity check; no Unity Editor needed.
import { readdirSync, readFileSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
export function audit(root) {
  const duplicates=[], invalid=[], seen=new Map();
  function walk(dir) {
    for(const entry of readdirSync(dir,{withFileTypes:true})) {
      if(['.git','Library','Temp','obj'].includes(entry.name)) continue;
      const p=join(dir,entry.name);
      if(entry.isDirectory()) {walk(p);continue;}
      if(!entry.isFile()||!entry.name.endsWith('.meta')) continue;
      const rel=relative(root,p).replaceAll('\\','/');
      const lines=[...readFileSync(p,'utf8').matchAll(/^guid:\s*(\S+)\s*$/gm)];
      if(lines.length!==1||!/^[0-9a-f]{32}$/.test(lines[0][1])) {invalid.push(rel);continue;}
      const guid=lines[0][1];
      if(seen.has(guid)) duplicates.push({guid,first:seen.get(guid),second:rel});
      else seen.set(guid,rel);
    }
  }
  walk(root);
  return {scanned:seen.size,duplicates,invalid};
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href) {
  const result=audit(resolve(process.argv[2]||'Assets'));
  console.log(JSON.stringify(result,null,2));
  if(result.duplicates.length||result.invalid.length)process.exitCode=1;
}
