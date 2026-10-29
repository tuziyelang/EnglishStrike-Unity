# English Strike — free automation milestone (2026-10-29)

## Goal
Create an inspectable GitHub-based queue and validation layer that costs **no additional AI API or Unity Cloud Build usage**. It prepares, but **does not yet implement**, unattended AI coding or Unity testing.

## Scope and responsibilities
- Planner/reviewer: ChatGPT (not automatically called by a GitHub Action).
- Dispatcher: GitHub Actions reads queue every half-hour **after this workflow is on default branch**. Dry-run only; no side effects.
- Coding: Codex only on a future explicitly authorized integration, never through current action.
- Scene runner: Unity Editor only on a future installed, verified machine; cloud build disallowed.
- Human: approve PR merge and paid execution; verify visuals on real Android device.

## Current dependency
The 2026-10-29 native PBR laser and Maul/wuhan efforts are in unmerged PR #14, head branch feature/wuhan-street-tower-visual-20261027. Queue references it but this automation branch is based on main and **does not import or overwrite PR #14**.

## Workflow
1. A maintainer edits Docs/Automation/TASK_QUEUE.json in a dedicated branch/PR.
2. A pull request touching automation files triggers Node.js schema and safety gates.
3. A scheduled check on the default branch reads the queue and writes a **GitHub Actions job summary only**.
4. 'ready' tasks are printed, but not executed and not marked as done. No issue changes, API requests, commits, or pulls are produced by the scheduler.
5. When a real executor is authorized in a subsequent milestone, implement lock, budget, review, evidence and rollback as a separate PR.

## Security
- GitHub token permissions: contents:read only; persist-credentials:false.
- No secrets or additional API keys.
- No Git push, no auto merge, no Unity CLI, no workflow chaining and no paid calls.
- Job timeout 5 minutes, concurrency cancellation.
- No queue-supplied commands executed.

## Activation limitation
A workflow committed solely on a feature branch does not activate GitHub's cron scheduling. It becomes eligible only after the owner reviews and merges this workflow onto the repo's default branch. Scheduled runs are best-effort, can be delayed or skipped. GitHub Actions on a private repo can consume account minutes or incur costs after free allowance is exhausted; **verify Actions budgets/disable billing if strict zero-charge is required**.

## Acceptance for milestone 1
- GitHub branch contains queue, validator, dry-run dispatcher, safety validator, docs and workflow.
- Node scripts pass in a test environment and are reproducible via local commands.
- A Draft PR targets main without altering main.
- Workflow acceptance is reported honestly: repository presence is different from successful GitHub Actions execution.
