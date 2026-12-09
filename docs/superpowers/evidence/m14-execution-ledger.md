# M14 ledger — five hand-made levels + level unlock (step 2 vertical slice)
Spec/plan: docs/superpowers/specs/2026-12-10-m14-five-levels-design.md. Request relayed from the Windows session (user's words:
"tự làm bước tiếp theo… gameplay có feeling và thân thiện về UI/UX"); the user also told this session directly to go on and report to Windows.
Core (TDD, RED seen as compile errors then failures): Levels (names, twists, waves L2–5, HP scales), WaveDef.HpScale in CombatSim.Spawn,
GameSettings Level/UnlockedLevel/BestStars (+ clamping of bad saves). LevelsTests, GameSettingsTests (+3), LevelBalanceTests (BuyerBot, 32 new seeds).
Balance: measured with LevelBalanceTests.Measure (Explicit, 48 seeds). HP scale ↔ BuyerBot win rate:
  L1 1.00 → 40% · L2 0.88 → ~35% · L3 1.10 → 27% · L4 1.15 → 23% · L5 0.95 → 23%.
Ruling: the plan's "HP scale never goes down" check dropped — hand-made waves differ in kind (L2 bats + raccoons are much harder than their HP says; L5 has 80 enemies), so difficulty comes from the waves, scale only tunes — cost: the scale column alone no longer reads as "difficulty".
Ruling: L2 got fewer bats than first written (3→1 in wave 2, 4→3 in wave 3, 5→4 in wave 5): with GD bats it was 6% even for the buying bot.
UI (PlayMode LevelFlowTests 9, written first; RED: compile, then 3 real failures — banner case, card name wrapping, on-screen check):
- HUD chip "LEVEL n" under the wave pill (opens the level map while preparing; same colour but inert in battle);
- level banner "LEVEL n / NAME" 2.2 s at each run start, drawn above the bag;
- result: NEXT LEVEL (L1–4 wins), green "LEVEL n UNLOCKED!" only the first time; stars remembered per level;
- LevelMapPanel: 5 cards (medal number, name, twist, best stars, PLAYING / NEW! / LOCKED), locked cards bump and do nothing.
Self-review of screenshots found and fixed: banner hidden under the bag; card name "SLIPPERY TRICKS" wrapping; greyed chip in battle;
threat line shrinking to 14 px on 4-kind waves (now ≤ 84 chars: two kinds named, "(+N more)", bats/boss/armour first — EnemyHintsTests).
Suites: EditMode 427/427 (+1 explicit), PlayMode 192/192 (+6 explicit), bots + galleries 4/4. Scenes: docs/superpowers/evidence/m14/.
Player GC gate: not run (Mac display asleep at night, see M13 ledger) — run it in the morning.

## Final review (opus) — no critical; 5 important, all fixed in one pass (tests written first, RED seen: 4 failures)
- banner covered the first-run tutorial → skipped while the tutorial shows (Fix_Banner_WaitsForTheTutorial_AndNamesTheTwist);
- LEVEL chip reached below the HUD band onto the summary line / detail card → a tag hanging from the wave bone inside the band, and the whole wave bone opens the map too (Fix_LevelChip_StaysInsideTheHudBand…);
- unlock saved at Victory but stars only when the result opened → both saved at Victory; the next level also becomes current then (Fix_StarsSaved…);
- tapping the PLAYING card threw the run away → it just closes the map (Fix_TappingThePlayingCard…);
- screenshot 04 predated the threat order → re-captured; order assertion added (it passed at once: the code was right, the picture old).
Also from the review (minor, done): banner names the twist (3 lines; base font set so the lines stay inside the ribbon, checked by test).
Ruling: tapping another opened card while preparing wave 2–5 still starts that level at once, no "abandon run?" — the user asked for no confirm on RESTART; same rule — cost: a mis-tap loses a run in progress.
Final: minor (deferred): no Settings → LEVELS entry (map reachable from the wave bone / chip while preparing).
Final: minor (deferred): level flow tests use DebugFinish, not a real wave-5 clear; no split-child HP-scale test (code path shared with Spawn).
Final: minor (deferred): the map fit check runs only at the test window size (layout scales to fit; iPad / 20:9 not captured).
Suites after fixes: EditMode 427/427, PlayMode 196/196 (+6 explicit); bots + galleries 4/4. Scenes re-captured in docs/superpowers/evidence/m14/.
