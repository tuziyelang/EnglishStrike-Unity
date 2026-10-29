# Quality gates — what counts as real evidence

| Gate | Owner | Required proof | Initial status |
| --- | --- | --- | --- |
| G0 Task and scheduling safety | GitHub Actions / Node.js | Queue schema, no paid calls, read-only cron/workflow policy; actual passing run log | PENDING live CI |
| G1 Code static review | Reviewer / Codex if authorized | Files reviewed, PR diff, C# risk review | NOT RUN |
| G2 Unity compile and EditMode | Unity Editor 6000.3.22f1 | Compiler log, EditMode suite summary, failing tests | BLOCKED, no editor environment |
| G3 Realistic URP render | Unity Editor and human | Captured Unity cameras from actual 3D assets and PBR materials; compare to user target | BLOCKED |
| G4 Real Android | Device tester | Installable APK, touch/aim/listening tests, FPS, memory/performance | BLOCKED |
| G5 Final release | Human owner | Visual sign-off and explicit authorization to merge/release | BLOCKED |

## Never conflate evidence
- Concept art is visual direction, **not** an in-game render.
- WebGL GLB/OBJ preview is a model preview, **not** a Unity game render.
- Importer C# committed to GitHub is **not** evidence that Unity compilation passed.
- EditMode tests defined in files are **not** passing tests until run.
- PR merged or APK released requires separate explicit owner decision.

## G0 validation commands
Run with Node.js 20+ at repository root; no npm install, account login or external service:
```sh
node tools/automation/validate-queue.mjs
node tools/automation/dispatch-dry-run.mjs
node tools/automation/verify-safety.mjs
```
The only workflow shell commands are those three read-only scripts.

## Failure and concurrency rules
- Validation failure blocks PR approval; do not claim automatic repair.
- One writable development task at a time after a later authorization milestone.
- No automatic retries for paid calls, builds, or developer agents.
- Quality gates only become PASS after logs or device proof exists.
