# English Strike — Unit 1 radio reply interaction (Draft)

This feature is an **optional, not scene-integrated** FPS interaction candidate for the Windows Unity 6.6 ES66 project.

## Curriculum boundary

- Unit 1 P11: **How are you today?** → **I'm fine.** / **I'm OK.** (first challenge uses I'm fine.)
- Unit 1 P8: **Goodbye!** (incorrect contextual reply to the question above).
- Unit 1 P9: **Nice to meet you!** → P11 **Nice to meet you, too!**.
- Unit 1 P11: **I'm OK.** (incorrect contextual reply to the greeting above).

All phrase IDs are from the existing `Assets/EnglishStrike/Resources/welcome-unit1.json`. The six referenced `Voice/*.wav` files were present in the remote repository. This feature must **not** claim these are original publisher audio tracks.

## How to integrate in a real local Unity scene

1. Compare the active ES66 workspace against this candidate before integrating any code. Do not overwrite the current local street rebuild.
2. Place `TextbookRadioResponseStation` on an existing **real 3D radio/checkpoint** prop with proper collision geometry (no primitives need to be added to the art scene).
3. Assign `challengeId` `unit1-how-are-you` or `unit1-nice-to-meet` and bind exactly two **different real Collider props** to `replyProps`, using their matching `phraseId` values.
4. Set `startOnEnable` for isolated validation; for production trigger `Begin()` when the player arrives at the station.
5. In desktop first-person Play Mode, hear the question, aim at a response prop, press **Q** to preview its reply, **E** to submit, **T** to replay the question. Wrong reply plays feedback and repeats the question; no health penalty. Correct reply awards the configured ammo amount; gunfire against enemies remains standard FPS.
6. For mobile HUD later, call `PreviewFocusedReply()`, `SubmitFocusedReply()`, and `ReplayQuestion()` from real mobile controls. Those bindings are **not** supplied in this prototype.
7. Inspect Unity Console, audio playback, collision/aim interaction, and UI radio arbitration. Do not merge until actual Unity EditMode and PlayMode tests pass.

## Design and safety limits

- No enemy head labels and no text-to-shoot quiz.
- No new words introduced by object names (`worldTargetId` is technical only).
- Physical reply stations must be visually indicated by the level designer; the script does not create any art assets.
- Listening-combat/routing radio is suspended while the station owns the radio, then restored.
- Choosing the contextually correct response is **not** sufficient to claim listening comprehension or oral fluency; add appropriately designed independent assessments later.
- Draft code only; no Unity compile, Play Mode, screenshot, Android device test or measured FPS has been carried out here.
