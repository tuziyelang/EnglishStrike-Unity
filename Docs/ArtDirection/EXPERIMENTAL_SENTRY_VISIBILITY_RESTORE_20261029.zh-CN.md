# Experimental 3D Sentry Preview — exact visibility restoration (2026-10-29)

## Real failure found in PR #14 source
Both `MaulPbrVisualPreview` and `SentryG03VisualPreview` were hiding all original MeshRenderers but restoring by setting every one to `enabled = true`. Wuhan graybox and older A1 meshes can already be intentionally hidden. Restoring a trial PBR robot could therefore reintroduce overlapping box geometry and spoil a real scene, even when the trial model itself is removed.

## Change
- Both experimental candidates now capture **each** original MeshRenderer's enabled flag in the existing `ExperimentalVisualRestoreState` component, hide only after successful candidate validation, and restore exact flags on normal restore or exceptions.
- G03 preview first removes an active Maul preview so trial candidates do not accumulate invisibly.
- No changes to EnemyBrain, EnglishTarget, Collider, Weapon.muzzle, HUD, scoring, listening mode, normal scene generation or main branch.
- New EditMode tests `ExperimentalSentryPreviewRestoreTests` assert that a previously hidden graybox remains hidden after both Maul and G03 restore; tests do not download assets or create a game scene.

## Evidence and limitations
Source audit verified that the previous Maul/G03 restore paths forcibly enabled every renderer, whereas the existing Laser preview already had correct per-renderer state capture. The new tests are **defined, not executed**: this environment has no Unity Editor/Android runner. The fix prevents a known state regression but is **not a visual quality approval**, Unity render, or FPS/performance measurement.

Next: run these two tests in Unity 6.3 EditMode and capture a genuine Unity screenshot with the candidate and its PBR material in Wuhan CombatLab. Keep this PR Draft; do not merge before real validation.
