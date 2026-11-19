# Build #5: preserve Test Runner bootstrap scene
Evidence: ba7bb80 revision logs empty bootstrap ready, EnteredPlayMode and timeScale=1 for 300 seconds; no test setup begin. Watchdog exits code 2; UBA fails on tests. No APK.
This disproves pause as the sole cause. Previous empty-Single-scene workaround did not solve the stall.
Source audit: Test Framework TaskList creates its bootstrap before PrebuildSetup; PlayModeRunTask waits for PlaymodeTestsController.ActiveController. Our prebuild called Generate(), whose NewScene Single closes existing scenes. The subsequent Single-mode empty scene replacement did the same. Loss of the runner scene/controller is the strongest source-supported explanation; exact execution needs a new cloud run.
Fix: keep public Generate() behavior for normal builds, add GenerateForTests() using an additive scene; explicitly make it active for generation, save existing CombatLab output, restore original active scene and close only generated scene. Prebuild no longer replaces all scenes; checks original runner scene remains loaded.
Files: ProjectBuilder.cs, CombatSceneBuildSetup.cs, this document. No runtime gameplay changes, no original meta changes, all tests/15 assertions and watchdog retained. main untouched.
Verification: remote source readback and diff inspection only; no Unity compilation or execution of this revision. Next cloud build must reach ES_TEST_STAGE setup begin, run all tests and export an actual APK before any success claim. Keep test failure gating enabled.
Source reviewed (mirror, not proof of exact installed 1.6.0 implementation):
https://github.com/needle-mirror/com.unity.test-framework/blob/master/UnityEditor.TestRunner/TestRun/TaskList.cs
https://github.com/needle-mirror/com.unity.test-framework/blob/master/UnityEditor.TestRunner/TestRun/Tasks/PlayModeRunTask.cs
