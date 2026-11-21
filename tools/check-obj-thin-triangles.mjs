import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';

// Detects skinny OBJ triangles that may cause unstable shading and texture artifacts.
export function inspectObj(text, threshold = 1e-4) {
  if (!(threshold > 0 && threshold < 1)) throw Error('threshold must be between 0 and 1');
  const vertices = [null];
  let faces = 0, triangles = 0, skinny = 0, invalid = 0;
  for (const raw of text.split(/\r?\n/)) {
    const s = raw.split('#', 1)[0].trim();
    if (s.startsWith('v ')) {
      const p = s.split(/\s+/).slice(1,4).map(Number);
      vertices.push(p.length === 3 && p.every(Number.isFinite) ? p : null);
    } else if (s.startsWith('f ')) {
      faces++;
      const indices = s.split(/\s+/).slice(1).map(token => {
        const rawIndex = token.split('/')[0];
        const n = /^[+-]?\d+$/.test(rawIndex) ? Number(rawIndex) : NaN;
        return Number.isSafeInteger(n) && n !== 0 ? (n < 0 ? vertices.length + n : n) : -1;
      });
      if (indices.length < 3 || new Set(indices).size !== indices.length) { invalid++; continue; }
      for (let i = 1; i < indices.length - 1; i++) {
        triangles++;
        const p = [indices[0], indices[i], indices[i+1]].map(j => vertices[j]);
        if (p.some(x => !x)) { invalid++; continue; }
        const [a,b,c] = p;
        // Scale edges to avoid overflow in squared distances and cross products.
        const u=b.map((value,k)=>value-a[k]), v=c.map((value,k)=>value-a[k]);
        const scale=Math.max(...u.map(Math.abs),...v.map(Math.abs));
        if (!Number.isFinite(scale) || scale === 0) {invalid++;continue;}
        const x=u.map(value=>value/scale), y=v.map(value=>value/scale);
        const cross=[x[1]*y[2]-x[2]*y[1],x[2]*y[0]-x[0]*y[2],x[0]*y[1]-x[1]*y[0]];
        const max=Math.max(Math.hypot(...x),Math.hypot(...y),Math.hypot(...x.map((value,k)=>value-y[k])));
        const quality=Math.hypot(...cross)/(max*max);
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
  assert.equal(inspectObj('v 0 0 0\nv 1e200 0 0\nv 0 1e200 0\nf 1 2 3').invalid,0);
  assert.equal(inspectObj('v 0 0 0\nv 1e200 0 0\nv 0 1e190 0\nf 1 2 3').skinny,1);
  assert.deepEqual(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 # face annotation'), inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3'));
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3.5').invalid, 1);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 9007199254740993').invalid, 1);
  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 1').invalid,1);\n  assert.equal(inspectObj('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3 2').invalid,1);\n  console.log('11 self-tests passed');
}
