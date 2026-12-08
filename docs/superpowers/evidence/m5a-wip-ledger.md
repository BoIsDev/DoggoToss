# SDD ledger — plan: docs/superpowers/plans/2026-12-08-m5a-optimize-qa.md
Pre-flight: tasks share no interfaces except KitArt (T2) used by T1 gate — T1 runs first, T2 re-runs it.
Task 1 (IN PROGRESS — paused at user request, session out of tokens):
- Gate: PerformanceTests.Battle_ZeroGcPerFrame wraps StepTicks(4) + every DoggoToss Update() in Is.Not.AllocatingGCMemory per frame; must run in a player: `PLATFORM=StandaloneOSX tools/run-tests.sh DoggoToss.Tests.PlayMode.PerformanceTests` (Editor adds uGUI/editor-only allocations; the frame-wide Recorder approach was dropped: test-runner noise).
- GcProbe_DetectsAllocation GREEN. Battle gate RED: 2168 allocs/180 frames at start → now 2 of 180 frames allocate.
- Fixed so far: NumberText cached popup strings; HP/coin HUD string tables; EnemyView pool prewarmed (64) + collection capacities; ProceduralArt hot caches by id/char/frame (closure-on-entry bug) — CachedLookups_DoNotAllocate RED (old code) → GREEN; no per-spawn new[] in SyncProjectiles; no speed label concat.
- Remaining 2 frames: last diagnosis pointed at a one-off sim tick with Throw events (likely first-use/JIT). A headless 4000-tick wave-5 warm-up sim (restoring Hp/Coins) was added; still 2 → next: re-add a per-part diag (tick / consume / sync / each Update, log event types) in the player, fix, get gate GREEN, then delete diagnostics and commit Task 1.
