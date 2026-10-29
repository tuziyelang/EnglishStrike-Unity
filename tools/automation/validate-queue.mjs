#!/usr/bin/env node
// Read-only queue validator. Node 20+ built-ins only; no GitHub, Unity, or AI API.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const queue = JSON.parse(readFileSync(resolve(root, 'Docs/Automation/TASK_QUEUE.json'), 'utf8'));
assert.equal(queue.schemaVersion, 1, 'Unsupported queue schema');
assert.equal(queue.repository, 'tuziyelang/EnglishStrike-Unity');
assert.equal(queue.executionMode, 'dry-run', 'Only dry-run is authorized');
for (const flag of ['allowPaidApi', 'allowUnityCloudBuild', 'allowAutoMerge', 'allowProductionWrites']) {
  assert.equal(queue.safety?.[flag], false, flag + ' must remain false');
}
assert.ok(Array.isArray(queue.tasks) && queue.tasks.length > 0 && queue.tasks.length <= 100);
const ids = new Set();
const states = new Set(['ready', 'blocked', 'planned', 'done']);
const executors = new Set(['read-only', 'codex', 'unity-editor', 'human']);
for (const task of queue.tasks) {
  assert.match(task.id, /^ES-AUTO-[0-9]{3}$/, 'Invalid task ID');
  assert.ok(!ids.has(task.id), 'Duplicate task ID: ' + task.id);
  ids.add(task.id);
  assert.equal(typeof task.title, 'string');
  assert.ok(task.title.trim().length >= 8);
  assert.ok(states.has(task.status), 'Unknown status: ' + task.status);
  assert.ok(executors.has(task.executor), 'Unknown executor');
  assert.ok(Number.isInteger(task.priority) && task.priority >= 0 && task.priority <= 100);
  assert.ok(Array.isArray(task.dependsOn));
  assert.ok(Array.isArray(task.acceptance) && task.acceptance.length > 0);
  assert.ok(task.acceptance.every(x => typeof x === 'string' && x.trim()));
  assert.equal(typeof task.evidence, 'string');
  assert.ok(typeof task.source === 'string' && task.source.trim());
  if (task.status === 'ready') {
    assert.equal(task.executor, 'read-only', 'Only non-executing tasks may be ready');
    assert.equal(task.dependsOn.length, 0, 'Ready task cannot require unfinished dependencies');
  }
  if (task.status === 'blocked') assert.ok(task.blockedReason?.trim(), 'Blocked task needs reason');
  assert.equal(task.command, undefined, 'Executable commands are not allowed in queue');
  assert.equal(task.script, undefined, 'Executable scripts are not allowed in queue');
}
for (const task of queue.tasks) {
  for (const dependency of task.dependsOn) {
    assert.ok(ids.has(dependency), 'Missing dependency ' + dependency);
    assert.notEqual(dependency, task.id, 'Self dependency');
  }
}
const byId = new Map(queue.tasks.map(t => [t.id, t]));
const visited = new Set();
function checkCycles(id, trail = new Set()) {
  assert.ok(!trail.has(id), 'Dependency cycle at ' + id);
  if (visited.has(id)) return;
  const next = new Set([...trail, id]);
  for (const d of byId.get(id).dependsOn) checkCycles(d, next);
  visited.add(id);
}
for (const task of queue.tasks) checkCycles(task.id);
console.log('PASS: queue schema, dependencies and zero-cost execution guard (' + queue.tasks.length + ' tasks).');
