import fs from 'node:fs';
import path from 'node:path';
// Read-only Wavefront OBJ/MTL binding check; not a render or Unity validation.
export function auditBindings(objText, mtlFiles) {
  const errors=[], declared=new Set(), used=new Set();
  for (const [file,content] of Object.entries(mtlFiles))
    for (const [i,raw] of content.split(/\r?\n/).entries()) {
      const line=raw.replace(/\s+#.*$/,'').trim();
      if (!line.startsWith('newmtl ')) continue;
      const name=line.slice(7).trim();
      if (!name) errors.push(`${file}:${i+1}: empty material name`);
      else declared.add(name);
    }
  for (const [i,raw] of objText.split(/\r?\n/).entries()) {
    const line=raw.replace(/\s+#.*$/,'').trim();
    if (!line.startsWith('usemtl ')) continue;
    const name=line.slice(7).trim();
    if (!name) errors.push(`OBJ:${i+1}: empty usemtl`);
    else used.add(name);
  }
  for (const name of used) if (!declared.has(name)) errors.push(`undefined material: ${name}`);
  return {declared:[...declared],used:[...used],errors};
}
if (process.argv[1] && path.resolve(process.argv[1])===path.resolve(new URL(import.meta.url).pathname)) {
  const obj=process.argv[2];
  if (!obj) {console.error('Usage: node audit-obj-mtl-bindings.mjs model.obj [materials.mtl ...]');process.exit(2);}
  const content=fs.readFileSync(obj,'utf8');
  const refs=[...content.matchAll(/^\s*mtllib\s+(.+)$/gm)].flatMap(x=>x[1].trim().split(/\s+/));
  const mtlPaths=process.argv.length>3?process.argv.slice(3):refs.map(x=>path.resolve(path.dirname(obj),x));
  const mtls={};let failed=false;
  for (const f of mtlPaths) try {mtls[f]=fs.readFileSync(f,'utf8');}catch {console.error(`Missing MTL: ${f}`);failed=true;}
  if (!mtlPaths.length) {console.error('No MTL files referenced or supplied');failed=true;}
  const result=auditBindings(content,mtls);
  for (const error of result.errors) console.error(error);
  console.log(`Used ${result.used.length} materials; declared ${result.declared.length}; errors ${result.errors.length}`);
  if (failed||result.errors.length) process.exitCode=1;
}