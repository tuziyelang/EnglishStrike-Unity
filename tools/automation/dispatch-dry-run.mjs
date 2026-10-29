#!/usr/bin/env node
// Simulation only: never runs a task, changes queue status, or calls external services.
import assert from 'node:assert/strict';
import { readFileSync, appendFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';

assert.ok(!process.argv.some(arg => arg === '--execute' || arg === '--run'), 'Execution not supported');
const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const queue = JSON.parse(readFileSync(resolve(root, 'Docs/Automation/TASK_QUEUE.json'), 'utf8'));
assert.equal(queue.executionMode, 'dry-run');
assert.equal(queue.safety.allowPaidApi, false);
assert.equal(queue.safety.allowUnityCloudBuild, false);
const pending = queue.tasks.filter(t => t.status === 'ready' && t.executor === 'read-only' && t.dependsOn.length === 0)
  .sort((a, b) => b.priority - a.priority || a.id.localeCompare(b.id));
const task = pending[0];
const message = task
  ? 'DRY RUN ONLY: would select ' + task.id + ' — ' + task.title + '. No task executed; queue unchanged.'
  : 'DRY RUN ONLY: no eligible read-only task. Nothing executed.';
console.log(message);
const summary = '## English Strike free scheduler check\n\n' + message + '\n\nPaid API: disabled. Unity cloud build: disabled. Automatic merge: disabled.\n';
if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, summary, 'utf8');
