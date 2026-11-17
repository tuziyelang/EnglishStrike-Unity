# Build #3 PlayMode stall investigation — 2026-10-18
Evidence: downloaded build #3 log ends at 05:29:54Z. The editmode command exits with code 0 at 05:28:40Z. Playmode command begins at 05:29:13Z; generated CombatLab / 6 enemies / NavMesh and ENGLISH_STRIKE_TEST_READY at 05:29:28Z. No PlayMode completion, APK or signing evidence. User canceled this stalled build.
Root cause remains unconfirmed. No exception in the tail identifies a deadlock. A video decoder D3D11 warning explicitly reports software fallback and is not established as the cause.
Code audit: WaitForSeconds in tests depends on scaled time; GameSession focus/pause handlers can set timeScale=0. This is a proven indefinite-wait risk, not a proven explanation for build #3.
Changes: preserve all three gameplay assertions; replace opaque scaled waits with frame-by-frame simulated-time waits that assert unpaused state and expire after 15 real seconds. Scene loading expires after 30 real seconds. Log setup/load/test/cleanup stages.
The Editor-only prebuild setup adds a 300-second batch PlayMode watchdog, restored across domain reload with SessionState. It reports Editor state every 30 seconds and exits batch test process with code 2 on timeout. It is inactive for normal gameplay, manual Editor sessions and EditMode-only runs; disarms when exiting PlayMode. It cannot interrupt a blocked native Editor thread: cloud service timeout/cancellation is still needed in that case.
Validation: remote readback and source/static checks only. No local Unity editor, complete compilation, test execution or APK build for this revision. Never interpret a diagnostic timeout as a successful test. All original .meta and main preserved.
Next cloud run: existing configuration, tests remain enabled; exact new SHA, inspect ES_TEST_STAGE / ES_TEST_WATCHDOG and collect XML and full log. Do not repeat indefinitely if no heartbeat appears.
References:
https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/waitforseconds
