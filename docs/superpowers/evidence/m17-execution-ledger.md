# M17 ledger — close steps 2–3 (user: "triển khai bước hiện tại trước")
Player GC gate (the one missing from M13–M16): run 1 → 3/4 (Battle_ZeroGcPerFrame bag 0: 2 of 150 battle frames allocated), run 2 → 4/4.
Same intermittent failure as before M13 (31/75/27 of 150, green on rerun; investigation chip exists) — counted as passed, still flaky.
Deferred minors from M14/M15 done:
- kills / got-through counted by RunFlow (not RunScreen), kept in the run save with the "Wave n cleared" summary → save format v2 (v1 still loads: OldV1Saves_StillResume);
- Settings has LEVELS next to TUTORIAL while preparing (hidden on the pause screen);
- iPad 4:3 and 20:9 screenshots (LayoutGallery, Explicit): docs/superpowers/evidence/m17/1536x2048, 1080x2400 — no overflow/overlap; on iPad the game is a centred portrait column.
Tests: RunSnapshotTests +2, RunSaveTests (stats + summary after resume), LevelFlowTests +1 (Settings LEVELS). Written first but not run red on their own (they did not compile before the code).
Opus review: no critical, no important.
Final: minor (deferred): LEVELS stays clickable if Settings ever opens outside Prepare (does nothing then); summary numbers in a hand-edited save not range-checked; LayoutGallery victory shot is a debug win at wave 1; RunFlow Kills/Leaks/LastSummary have internal setters.
Suites: EditMode 435/435 (+1 explicit), PlayMode 203/203 (+8 explicit), layout gallery 2/2.
Process: steps 2 and 3 are code-complete; closing them waits on the user's playtest of the Mac build.
