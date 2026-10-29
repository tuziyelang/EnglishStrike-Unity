#!/usr/bin/env node
// A conservative workflow safety gate. This does not substitute for Unity tests.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, resolve } from 'node:path';
const root = resolve(dirname(fileURLToPath(import.meta.url)), '../..');
const workflow = readFileSync(resolve(root, '.github/workflows/english-strike-free-queue.yml'), 'utf8');
assert.match(workflow, /permissions:\s*\n\s+contents: read/);
assert.match(workflow, /cron: ['"]\*\/30 \* \* \* \*['"]/);
assert.match(workflow, /timeout-minutes:\s*5/);
assert.match(workflow, /ES_AUTOMATION_MODE: dry-run/);
assert.match(workflow, /cancel-in-progress:\s*true/);
assert.ok(!/secrets\.|git push|gh workflow run|npm install|npx |curl |wget |openai api|unity -batchmode/i.test(workflow),
  'Workflow contains paid, network, build, or write-capable steps');
const commands = [...workflow.matchAll(/^\s*- run:\s*(.+)$/gm)].map(m => m[1].trim());
assert.deepEqual(commands, [
  'node tools/automation/validate-queue.mjs',
  'node tools/automation/dispatch-dry-run.mjs',
  'node tools/automation/verify-safety.mjs'
]);
console.log('PASS: workflow read-only permissions, half-hour schedule, dry-run and safety restrictions.');
