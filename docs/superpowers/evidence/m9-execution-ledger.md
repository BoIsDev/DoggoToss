# M9 ledger — Victory / Defeat / Settings popups from the team's Google Flow design (2026-12-09)
Process step: 2/4 (lock UI, screens & popups). Source: https://flow.google.com/project/9328aa1f-ed1e-4c5f-9ef6-443928fa1592 (17 images at 1K, downloaded with the user's OK).
Pipeline: tools/kit/flow/process_flow.py → Assets/_Game/Resources/Kit/Popup (23 sprites, 2.1 MB); raw/ (14 MB) git-ignored.
Ruling: headers keep their printed titles (VICTORY!, DEFEAT, SETTINGS, STAGE COMPLETED!, SO CLOSE!) — they never change; all run numbers are live text.
Ruling: body rebuilt from the empty frame (bottom band + cream + mirrored band) as a 9-slice — no printed text, any height.
Ruling: Victory stars by HP left (≥70% 3, ≥35% 2, alive 1) — not in the GD; the design shows three stars — cost: a designer may want another rule.
Ruling: REVIVE and MENU left out of Defeat (REVIVE = ads, step 6; no Home screen yet); NEXT STAGE shows as PLAY AGAIN until levels exist.
Ruling: Music / Sound became on/off switches (off ↔ default 30% / 70%) to follow the design; the 10% steps are gone.
Ruling: Vibration is stored only; native haptics come with M5b.
Ruling: the popup tests were written before the code but not run RED individually (compiled together).
Fix during build: buttons carried the generator's grey drop shadow (pill drawn at 60% height) — cropped to the coloured part, 9-slice 94 px caps.
Final: review opus — 0 Critical, 1 Important (fixed), 9 Minor.
Final: fixed missing-art fallback (white slab, no title) — MissingArt_FallsBackToTextTitles RED→GREEN; stars/reward icons hide without art.
Final: Ruling: double Show within the pop tween — ShowingTwiceQuickly_KeepsPlayAgainBesideViewBag passed before the fix (not reproduced); Complete(_panel) at the top of Show added anyway as a cheap guard.
Final: Layout guard for Show before the first Relayout (W ≤ 0) — not covered by a test (Bind always relayouts first).
Final: minor (deferred): Play again does not scale with the popup during its 0.28 s pop.
Final: minor (deferred): a single missing toggle sprite leaves a tinted on-sprite (IsOn wrong).
Final: minor (deferred): music/sound come back at the default, not the last level.
Final: minor (deferred): FullRunPlaytest comment says "raise music" but the tap mutes it.
Final: minor (deferred): StarsFor doc comment order / float thresholds; Reduce Motion row uses the star icon.
Final: minor (deferred): process_flow.py — hard-coded crops tied to these renders (no size check), trim_colour fails on an empty selection, cut_below would eat a bone label if a crop is tightened, header frame fragments under the ribbons.
Suites: EditMode 411/411, PlayMode 165/165, bots 2/2.

## M9b — pause is the Settings popup (user request, 2026-12-09)
Pause modal removed; pausing a battle (pause square, focus loss) opens Settings in battle mode: RESUME (green) + RESTART (orange) instead of CLOSE; preparing keeps CLOSE. The extra "?" square in battle was removed.
Ruling: RESTART asks once ("SURE?", second tap restarts) — losing a run to a stray tap is worse than one extra tap — cost: the user may want a single tap.
Tests rewritten for the new flow (M6Fidelity pause test, M6Minor two tests, SettingsTests, HudStripTests); written after the code, so not seen RED.
Final: review opus — 0 Critical, 0 Important. Fixed minor #2 (SettingsTests used the now-hidden "?" in battle → PauseButton).
Final: minor (deferred): Settings opened in prepare mode stays in prepare mode if a battle starts under it (code-only path; the dim blocks Battle for players).
Final: minor (deferred): first RESTART tap plays the error sound; "SURE?" stays armed while other toggles change.
Final: minor (deferred): REPLAY TUTORIAL is shown disabled in battle (could be hidden).
Final: minor (deferred): dead placement branch in HudView.SetBattleControls; BuildPrompt still mentions PauseModal / GD 9.2 modal wording.
Final: minor (deferred): no tests yet for SURE? reset after resume, popup hidden when a paused battle ends, focus loss → popup.
GC gate: one run 75/150 frames, rerun 4/4 — second unexplained flake today; investigation spawned as a separate task.
Suites: EditMode 411/411, PlayMode 165/165.

## M9c — RESTART without confirm (user request)
The user removed the "SURE?" step: RESTART starts the run over at once. Test Pause_IsTheSettingsPopup_ResumeContinues_RestartIsImmediate updated.
