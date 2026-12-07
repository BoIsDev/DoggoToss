# SDD ledger — plan: /Users/bao.nguyen/Documents/GitHub/DoggoToss/docs/superpowers/plans/2026-12-07-m2-combat-core.md

Pre-flight: T1 CombatDef/Vec2/EnemySkill → T2..T7 (match); T2 CombatSim ctor(BalanceDef, RunState, WaveDef, uint) → T3..T9 (match); T4 HitInfo/ApplyHit → T5..T7 (match); T3 ProjectileState placeholder filled by T5 (T5 defines fields) — ok; T9 RunFlow → T10 (match).
Task 1: Ruling: CombatDef is a [Serializable] field class (DoggoX/DoggoY floats + DoggoPos property) stored as-is in CombatSO.data — avoids hand-copying ~35 fields; Vec2 is readonly so not Unity-serializable — none
Task 1: Ruling: numbers live in GdV1.Combat() initializer, CombatDef has no defaults — Global Constraint "GD numbers only in GdV1" — none
Task 1: complete (commits d1a6c2b..acb2c89, tests: tools/run-tests.sh → total="138" passed="138" failed="0" )
Task 2: Ruling: CombatSim split into partial files (CombatSim.cs core/enemies, .Throwing.cs, .Projectiles.cs, later .Hits.cs) — keeps each file focused while sharing private state — none
Task 2: Ruling: added tests FlyerGroup_And_Boss_Gaps and Tick_AfterOutcome_DoesNothing; spawn time compare uses 1e-4 epsilon — float sums vs tick multiples — a spawn could shift one tick in extreme schedules
Task 2: complete (commits acb2c89..b68eaf6, tests: tools/run-tests.sh → total="149" passed="149" failed="0" )
Task 3: Ruling: ProjectileState deferred to Task 5 (Launch stub + Throw event only) — nothing consumed it in Task 3 — none
Task 3: Ruling: added test Cooldown_IsBaseWhenAboveMotion and DebugKill hook — pins the non-floored cooldown path — none
Task 3: complete (commits b68eaf6..f0ee13d, tests: tools/run-tests.sh → total="157" passed="157" failed="0" )
Task 4: Ruling: HitInfo lives in DamageCalc.cs with factory HitInfo.For(def, level, dmgBonus, critBonus, combat, uid) and carries SlowDuration/HealPerKill; crit RNG sampled only when chance > 0 — fewer RNG draws, still deterministic — none
Task 4: Ruling: armor always applies (Fish armor-ignore comes with Fish in M3) — no M2 item ignores armor — none
Task 4: complete (commits f0ee13d..77d63b4, tests: tools/run-tests.sh → total="170" passed="170" failed="0" )
Task 5: Ruling: projectile kind and splash chosen by item id in CombatSim (KindOf/Splashes) instead of new ItemDef data fields — behaviour, not a number; M3 may move it to data when 12 items exist — a renamed item id would silently fall back to Arc
Task 5: Ruling: HitMask uses enemy id % 64 — ids per wave stay < 64 in GD waves (max 16 + summons) — collision if a wave ever spawns 64+ enemies
Task 5: complete (commits 77d63b4..3a8a80b, tests: tools/run-tests.sh → total="174" passed="174" failed="0" )
Task 6: Ruling: a Tennis flight whose target died still uses its flight (lands, then hops from the landing point with the remaining budget) — GD only says lost hops are not refunded; applied the same to the first flight — Tennis might deserve a free retarget on the first flight
Task 6: Ruling: test window in Tennis tests widened 2.0→2.2 s (4th hop lands at 2.13 s) — test timing bug, not code — none
Task 6: complete (commits 3a8a80b..53cc285, tests: tools/run-tests.sh → total="178" passed="178" failed="0" )
Task 7: Ruling: Sweep_DoesNotTunnel replaced by Frisbee_ExitPoint_IsOnFieldEdge + the segment-distance unit test (Vec2Tests) — per-tick travel (~0.02) is far below 2×0.055 so a tunnelling setup cannot be built through public behaviour; the sweep itself uses DistanceToSegment — a regression to point checks would not be caught by a dedicated test
Task 7: Ruling: dodged/blocked hits still mark the enemy in the per-direction hit mask — GD "each enemy hit at most once per direction" — none
Task 7: complete (commits 53cc285..1e92d34, tests: tools/run-tests.sh → total="183" passed="183" failed="0" )
Task 8: Ruling: determinism test compares two full runs per seed; the "regardless of chunking" half moves to Task 10 (FixedStepper accumulator test) — the sim has no chunking API, chunking lives in the presentation loop — none
Task 8: balance smoke — starter wave 1: 10/10 seeds WaveCleared hp=100 leaks=0; starter wave 2 (after wave 1): 5 leaks every seed, Defeat 4/10, others hp 1-2 — matches GD 8 "passes wave 1, usually short in wave 2"
Task 8: complete (commits 1e92d34..e8d4a6a, tests: tools/run-tests.sh → total="188" passed="188" failed="0" )
Task 9: Ruling: RunFlow keeps the finished CombatSim in Battle (not null) and exposes BattleSeed/Balance — the view reads the final tick events after the phase changes; seed exposure makes the per-run seed testable — none
Task 9: complete (commits e8d4a6a..0feb821, tests: tools/run-tests.sh → total="196" passed="196" failed="0" )
Task 10: Ruling: Battle button shares the bottom row with Supplies (36% width, 140 tall) and a one-line wave preview sits above the bag — GD asks for Battle 72-80 px; the rough M1 row height is kept until M4 art — oversized button
Task 10: Ruling: in Battle the bag drops to the bottom and the field fills HUD→bag (LayoutMath.BattleBagY/BattleFieldHeight) — first capture showed half the screen empty and tiny enemies; GD 2 says the field expands in battle — none
Task 10: Ruling: field drawn with uniform scale (FieldMapper) so on-screen distances match ranges; speed 1x/2x/4x is a HUD button in dev builds instead of the debug panel (panel hides in battle) — none
Task 10: Ruling: run seed = Environment.TickCount at NewRun — different runs differ; tests drive RunFlow directly — a bug report cannot replay a run without logging the seed (add in M5)
Task 10: Ruling: Pause_StopsSim waits real seconds instead of frames — batchmode frames are far shorter than one 1/60 s tick (root cause of the first failure) — none
Task 10: complete (commits 0feb821..5c87622, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="18" passed="18" failed="0" )
Final review: opus subagent — 0 Critical, 2 Important, 9 Minor; verdict "ready to merge with fixes"
Final: fixed zero-GC test could not catch allocations and spawns allocated (BalanceDef.Enemy lambda) — Tick_AllocatesZeroBytes_IncludingSpawns (Unity Is.Not.AllocatingGCMemory + canary) RED→GREEN, EditMode 205/205
Final: fixed HP-persistence test passed even if HP reset each wave — HP must be in [70,80]; verified by temporary mutation (reset HP in StartBattle → test failed), reverted, EditMode 205/205
Final: fixed (re-graded Minor→Important) drag in progress when Battle starts could still sell/move an item mid-battle (coins while the item keeps fighting) — DragInProgress_WhenBattleStarts_IsCancelled_NoSell RED→GREEN, PlayMode 19/19
Final: Ruling: Task 9 claim "view reads final tick events" is false — Battle.End() deactivates the view before Consume, so the killing blow / final leak number is not shown; accepted for rough M2, M4 adds an end-of-wave hold — players see the result panel without the last hit
Final: Ruling: deaths resolve inside each hit instead of a separate step (GD 6.4 lists hits then deaths) — a second arrival on an already-dead enemy does nothing (Tennis hops on) which is the intuitive outcome — differs from GD if the designer wanted simultaneous hits to both land
Final: minor (deferred): sim Time is a float sum (Time += Dt); use an int tick counter
Final: minor (deferred): battle presentation allocates per frame (hit number strings, EnemyView reassign, views created mid-battle) — M5 GC pass
Final: minor (deferred): BattleView.Layout mid-battle does not reposition ground/Doggo (rotation/safe-area change)
Final: minor (deferred): floating numbers keep fading while paused
Final: minor (deferred): enemy/projectile pool overflow (64) fails silently — add assert before M3 summons
Final: minor (deferred): test gaps — Water splash on neighbours after target death, sim-level crit rate, support-only bag, 4x speed capped at low fps
Playtest (UiBot, real EventSystem raycasts, 1080x1920): full run Prepare→drag/merge/buff/sell→wave1→wave2→Victory→Play again — all actions behaved correctly (log: docs/superpowers/evidence/playtest/playtest-log.txt)
Playtest: fixed damage numbers piling up unreadably and covering HP bars (GD 9.1) — HitNumberStack merges hits per enemy within 0.3 s, shown above the head; HitNumberStackTests RED(compile)→GREEN, EditMode 211/211
Playtest: fixed Bone projectile invisible on the pale ground — dark Outline rim on projectiles; verified by screenshot (visual only, no test)
Playtest: note (not fixed): enemies in the same lane overlap when a faster one catches up (GD defines no separation); battle speed persists across waves (player choice)
