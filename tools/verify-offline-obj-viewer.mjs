#!/usr/bin/env node
/* Offline verification of the self-contained mobile OBJ viewer.
   No dependencies, network, Unity Editor, cloud credentials or build minutes. */
import { readFileSync } from "node:fs";
import { createHash } from "node:crypto";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import vm from "node:vm";
import assert from "node:assert/strict";

const dir = dirname(fileURLToPath(import.meta.url));
const viewer = readFileSync(join(dir, "offline-obj-viewer.html"), "utf8");
const script = viewer.match(/<script>([\s\S]*?)<\/script>/i)?.[1];
assert.ok(script, "Viewer should contain a JavaScript script block");
new vm.Script(script, { filename: "offline-obj-viewer.browser.js" });

const packed = script.match(/^const BUILT_IN_MODELS=(.+);$/m)?.[1];
assert.ok(packed, "Viewer should embed actual OBJ/MTL source files");
const models = JSON.parse(packed);
assert.deepEqual(models.map(x => x.name),
  ["ES_Sentry_A1", "ES_Drone_A1", "ES_XR24_A1"]);
const folder = join(dir, "..", "Assets", "EnglishStrike", "ArtSource", "Combat");

function gitBlobSha(content) {
  const bytes = Buffer.from(content, "utf8");
  const prefix = Buffer.from("blob " + bytes.length + "\0");
  return createHash("sha1").update(prefix).update(bytes).digest("hex");
}

for (const model of models) {
  assert.match(model.name, /^ES_(?:Sentry|Drone|XR24)_A1$/);
  const obj = readFileSync(join(folder, model.name + ".obj"), "utf8");
  const mtl = readFileSync(join(folder, model.name + ".mtl"), "utf8");
  assert.equal(model.obj, obj, model.name + " OBJ was changed after embedding");
  assert.equal(model.mtl, mtl, model.name + " MTL was changed after embedding");
  assert.equal(gitBlobSha(obj), model.sourceSha, model.name + " Git blob fingerprint mismatch");
  assert.ok(mtl.includes("newmtl"), model.name + " material file incomplete");


  // Prevent silently falling back to default colors for unresolved OBJ materials.
  const definedMaterials = new Set();
  for (const line of mtl.split(/\r?\n/)) {
    const match = /^\s*newmtl\s+(\S+)\s*(?:#.*)?$/.exec(line);
    if (match) {
      assert.ok(!definedMaterials.has(match[1]), model.name + " duplicate MTL definition: " + match[1]);
      definedMaterials.add(match[1]);
    }
  }
  assert.ok(definedMaterials.size > 0, model.name + " no material definitions");
  const usedMaterials = new Set();
  const referencedLibraries = new Set();
  for (const line of obj.split(/\r?\n/)) {
    const use = /^\s*usemtl\s+(\S+)\s*(?:#.*)?$/.exec(line);
    if (use) usedMaterials.add(use[1]);
    const lib = /^\s*mtllib\s+(\S+)\s*(?:#.*)?$/.exec(line);
    if (lib) referencedLibraries.add(lib[1]);
  }
  assert.deepEqual([...referencedLibraries], [model.name + ".mtl"],
    model.name + " must reference its bundled MTL");
  assert.ok(usedMaterials.size > 0, model.name + " no usemtl bindings");
  for (const name of usedMaterials) {
    assert.ok(definedMaterials.has(name), model.name + " missing material: " + name);
  }

  let vertices = [];
  let activeMaterial = null;
  const facesByMaterial = new Map();
  let count = 0;
  let degenerate = 0;
  for (const line of obj.split(/\r?\n/)) {
    const materialDirective = /^\s*usemtl\s+(\S+)\s*(?:#.*)?$/.exec(line);
    if (materialDirective) {
      activeMaterial = materialDirective[1];
      assert.ok(definedMaterials.has(activeMaterial), model.name + " undefined active face material");
    }
    if (line.startsWith("v ")) {
      const v = line.trim().split(/\s+/).slice(1, 4).map(Number);
      assert.ok(v.length === 3 && v.every(Number.isFinite), model.name + " invalid vertex");
      vertices.push(v);
    } else if (line.startsWith("f ")) {
      assert.ok(activeMaterial, model.name + " face without assigned material");
      facesByMaterial.set(activeMaterial, (facesByMaterial.get(activeMaterial) || 0) + 1);
      const ids = line.trim().split(/\s+/).slice(1).map(v => Number(v.split("/")[0]) - 1);
      assert.equal(ids.length, 3, model.name + " unexpected non-triangle face");
      assert.ok(ids.every(id => Number.isInteger(id) && id >= 0 && id < vertices.length),
        model.name + " invalid face index");
      const [a, b, c] = ids.map(i => vertices[i]);
      const u = b.map((x, i) => x - a[i]);
      const v = c.map((x, i) => x - a[i]);
      const area = Math.hypot(
        u[1] * v[2] - u[2] * v[1],
        u[2] * v[0] - u[0] * v[2],
        u[0] * v[1] - u[1] * v[0]);
      if (area < 1e-9) degenerate++;
      count++;
    }
  }
  assert.equal(degenerate, 0, model.name + " zero-area triangles");
  assert.equal([...facesByMaterial.values()].reduce((a, b) => a + b, 0), count,
    model.name + " incomplete per-face material coverage");
  assert.ok(count > 500, model.name + " unexpectedly empty");
  process.stdout.write(model.name + ": " + vertices.length +
    " vertices, " + count + " valid triangles; embedded SHA OK\n");
}
assert.ok(!/<script[^>]+src=/i.test(viewer), "Viewer must not load code from a CDN");
assert.ok(!/<iframe/i.test(viewer), "Viewer must be a standalone page");
process.stdout.write("Offline HTML syntax and all three embedded mesh sources verified.\n");
