import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';

// Detects skinny OBJ triangles that may cause unstable shading and texture artifacts.
export function inspectObj(text, threshold = 1e-4) {
  if (!(threshold > 0 && threshold < 1)) throw Error('threshold must be between 0 and 1');
  const vertices = [null];
  let faces = 0, triangles = 0, skinny = 0, invalid = 0;
  for (const raw of text.split(/\r?\n/)) {
    const s = raw.trim();
    if (s.startsWith('v ')) {
      const p = s.split(/\s+/).slice(1,4).map(Number);
      vertices.push(p.length === 3 && p.every(Number.isFinite) ? p : null);
    } else if (s.startsWith('f ')) {
      faces++;
      const indices = s.split(/\s+/).slice(1).map(token => {
        const n = Number(token.split('/')[0]);
        const index = n < 0 ? vertices.length + n : n;
        // OBJ indices must resolve against vertices defined at this face, not later lines.
        return Number.isInteger(n) && n !== 0 && index > 0 && index < vertices.length ? index : -1;
      });
      if (indices.length < 3) { invalid++; continue; }
      for (let i = 1; i < indices.length - 1; i++) {
        triangles++;
        const p = [indices[0], indices[i], indices[i+1]].map(j => vertices[j]);
        if (p.some(x => !x)) { invalid++; continue; }
        const [a,b,c] = p;
        const d = (x,y) => x.reduce((sum,v,k) => sum + (v-y[k])**2,0);
        const max=Math.max(d(a,b),d(b,c),d(c,a));
        if (!Number.isFinite(max) || max === 0) {invalid++;continue;}
        const u=b.map((v,k)=>v-a[k]), v=c.map((x,k)=>x-a[k]);
        const cross=[u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]];
        const quality=Math.sqrt(cross.reduce((sum,x)=>sum+x*x,0))/max;
        if (!Number.isFinite(quality)) invalid++;
        else if (quality < threshold) skinny++;
      }
    }
  }
  return {vertices:vertices.length-1,faces,triangles,skinny,invalid,threshold};
}
if (process.argv[1]?.endsWith('check-obj-thin-triangles.mjs') && process.argv.length > 2 && process.argv[2] !== '--self-test') {
  const result=inspectObj(readFileSync(process.argv[2],'utf8'), Number(process.argv[3]??1e-4));
  console.log(JSON.stringify(result,null,2));
  if(result.skinny || result.invalid)process.exitCode=1;
}
if(process.argv.includes('--self-test')) {
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3').skinny,0);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 0.00000001 0\nf 1 2 3').skinny,1);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nf 1 2 9').invalid,1);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf -3 -2 -1').invalid,0);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nf 1 2 3\nv 0 1 0').invalid,1);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3').invalid,0);
  console.log('6 self-tests passed');
}
