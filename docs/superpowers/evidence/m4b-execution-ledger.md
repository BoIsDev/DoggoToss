# SDD ledger — plan: docs/superpowers/plans/2026-12-07-m4b-tutorial-settings.md
Pre-flight: T2 consumes T1 GameSettings/ISettingsStore; T3 consumes T2 Bootstrap.Settings/SaveSettings; T4 consumes T1 TutorialFlow + T3 ReplayTutorial — names consistent.
Task 1: Ruling: starting a battle finishes the tutorial from any step — a player who already battles needs no more hints — cost: step 2 hint skipped for players who rush.
Task 1: complete (commits 17fd678..ac8ea48, tests: tools/run-tests.sh → total="361" passed="361" failed="0" )
Task 2: complete (commits ac8ea48..41d4cee, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="48" passed="46" failed="0" )
Task 3: complete (commits 41d4cee..ee31cec, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="50" passed="48" failed="0" )
Task 4: Ruling: a bag item's detail panel does not count as 'tap a shop card' (only the panel with a Buy button does) — matches the hint text — none.
Task 4: complete (commits ee31cec..e8785ba, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="55" passed="53" failed="0" )
Task 5: finding fixed: tutorial frame offset by half the screen — Highlight_FramesTheTarget RED→GREEN.
Task 5: complete (commits e8785ba..7d507c9, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="56" passed="54" failed="0" )
Final review: opus reviewer, no Critical, 2 Important.
Final: fixed bubble covering bag/stash and Skip over stash slot 5 — Bubble_NeverCoversPlayAreas RED→GREEN, suite 361/361 + 57/57.
Final: fixed tests inheriting developer PlayerPrefs (Reduce Motion on broke shake tests) — temporary poison test made BattleJuiceTests RED, ResetPrefs in every scene-loading SetUp → GREEN.
Final: fixed (re-graded from Minor) Replay tutorial pressed in battle did nothing — ReplayTutorial_OnlyWhilePreparing RED→GREEN.
Final: fixed (re-graded from Minor) impossible step-1 hint after Water sold — WaterSold_MovesPastStepOne RED→GREEN.
Final: Ruling: test helpers delete the dt.* PlayerPrefs keys — the editor shares PlayerPrefs with tests; a developer's own settings reset after a test run — cost: re-set volume once.
Final: minor (deferred): tutorial Tick enumerates yield iterators (2 small allocs/frame in Prepare) and re-colours 4 edges per frame.
Final: minor (deferred): no PlayMode test for opening a shop card before dragging Water (EditMode covers the flow).
Final: minor (deferred): HUD Settings button overlaps debug-only Speed button below ~895 px stage width.
Final: minor (deferred): AudioPlayer.MusicVolume initial 0.25 differs from GameSettings default 0.3 (overwritten at boot).
Final: minor (deferred): spec's "hand pointer" is a pulsing frame only; HUD label "Settings" instead of a gear glyph.
