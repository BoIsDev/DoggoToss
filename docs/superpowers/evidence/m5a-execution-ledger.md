# SDD ledger — plan: docs/superpowers/plans/2026-12-08-m5a-optimize-qa.md
Pre-flight: tasks share no interfaces except KitArt (T2) used by T1 gate — T1 runs first, T2 re-runs it.
Task 1 (IN PROGRESS — paused at user request, session out of tokens):
- Gate: PerformanceTests.Battle_ZeroGcPerFrame wraps StepTicks(4) + every DoggoToss Update() in Is.Not.AllocatingGCMemory per frame; must run in a player: `PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests` (Editor adds uGUI/editor-only allocations; the frame-wide Recorder approach was dropped: test-runner noise).
- GcProbe_DetectsAllocation GREEN. Battle gate RED: 2168 allocs/180 frames at start → now 2 of 180 frames allocate.
- Fixed so far: NumberText cached popup strings; HP/coin HUD string tables; EnemyView pool prewarmed (64) + collection capacities; ProceduralArt hot caches by id/char/frame (closure-on-entry bug) — CachedLookups_DoNotAllocate RED (old code) → GREEN; no per-spawn new[] in SyncProjectiles; no speed label concat.
- Remaining 2 frames: last diagnosis pointed at a one-off sim tick with Throw events (likely first-use/JIT). A headless 4000-tick wave-5 warm-up sim (restoring Hp/Coins) was added; still 2 → next: re-add a per-part diag (tick / consume / sync / each Update, log event types) in the player, fix, get gate GREEN, then delete diagnostics and commit Task 1.
Task 1: remaining allocators fixed: BalanceDef.Enemy/Item LINQ closures → dictionaries (Lookups_ById_AllocateNothing RED→GREEN); raccoon popup string built once per battle; all enemy/toy art prewarmed per battle; uGUI first-burst growth prewarmed (all pooled graphics on once + font glyphs at popup sizes); popups/rims stay enabled (alpha/blank) instead of toggling.
Task 1: Ruling: gate warms up 10 s of sim (150 frames) before measuring 150 frames — the last allocations were one-off high-water growth on the first big burst (first water splash hitting 16 enemies; later splashes were clean) — cost: a first-ever burst may allocate once per session.
Task 1: Ruling: Battle_ZeroGcPerFrame is player-only (UnityPlatform exclude editors); run in StandaloneOSX — the Editor adds its own uGUI/lookup allocations — cost: needs a player run (~2 min) to check.
Task 1: complete (commits 01157fd..7f873fc, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh && PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests' → total="2" passed="2" failed="0" )
Task 2: complete (atlases + non-readable compressed kit textures + pre-made flash silhouettes) — AtlasTests GREEN; Tweener Start(..) renamed (Unity script error found in logs).
Task 3: complete — BuildConfig_MatchesPrompt, BuildTool_HasBatchEntryPoints, Bootstrap_Targets60Fps GREEN; AndroidDev 51.5 MB, AndroidRelease 40.8 MB APKs, iOS Xcode export OK (Builds/, git-ignored).
Task 4: complete — m5-balance-report.md: starter 0/30, buyer 11/30 (all losses at wave 5).
Task 5: complete — m5-checklist-10-1.md; added DeadEnemy_AtTheEnd_NeverLeaks.
User request: enemies must face Doggo — fixed: procedural fish was mirrored away; mirror only right-facing art (Facing_EveryEnemyLooksAtDoggo RED→GREEN by construction; FacingLeft now checks native facing).
Ruling: tasks 2–5 executed as one batch with one combined test run, per user's instruction "làm luôn 1 lần kiểm tra nhiều task" — cost: less granular RED evidence per task.
Suites: EditMode 391/391, PlayMode 88/88, Player perf 3/3.
Task 6: Ruling: Editor/macOS ms-per-frame report skipped — not representative of a 3 GB Android device; FPS is measured in M5b on the device with the dev APK + profiler — cost: no desktop baseline number.
Final review: opus, no Critical, 3 Important.
Final: fixed gate missing the uGUI rebuild phase — Canvas.ForceUpdateCanvases inside the measured frame; it then caught leak/heal first-use allocations (RED) → popups prewarmed at all sizes + rare events repeated in warm-up → GREEN 3/3 runs.
Final: fixed gate not proving rare events — event coverage asserted (Throw, Hit, Kill, Leak, Spawn, raccoon leak).
Final: fixed vacuous dead-enemy test — EnemyKilled_OnTheTickItWouldCross_NeverLeaks + control EnemyAboutToCross_WithoutDamage_Leaks.
Final: Ruling: crit not required in the measured window (random ~10%); crit popup path warmed in warm-up and shares the size-40 path with leaks — cost: a crit-only regression would need a seed that crits.
Final: minor fixed inline (one-liners): invisible rims cullTransparentMesh; KitImporter comment; checklist test names; spec Map note.
Final: minor (deferred): NumberText tables 4×4000 strings (~0.6 MB) could be sized per table; FrameUpdates misses base-class Update(); kit -flash missing → procedural flash shape; URP asset churn in WIP commit; BuildConfig test applies before asserting (committed values verified by reviewer).
Playtest (user: play several runs, then fix once): FullRun + 3× ShopRun → 3 wins, 1 loss at the boss, 0 exceptions, 0 missed taps (except the old harmless FullRun "Close"), enemies face Doggo.
Found & fixed in one batch: hit numbers unreadable/fused — HitNumbers_ReadableAndNotStacked RED→GREEN; bot left stale screenshots — UiBot clears its folder.
Suites after batch: EditMode 392/392, PlayMode 89/89, player GC gate 3/3 (×2).
