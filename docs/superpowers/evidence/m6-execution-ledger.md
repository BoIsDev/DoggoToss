# SDD ledger — plan: docs/superpowers/plans/2026-12-08-m6-gameplay-fidelity.md
Pre-flight: Task 2 consumes the test API of Task 1 (Rings, CooldownVisible/Fill, ViewOfEnemy/ShowsCharge/ShowsEnrage, PauseMenu, Result.ViewBag/BoxShown, Backpack.HighlightOf) — all implemented with those names.
Task 1: complete (tests committed red; RunLoopTests.Defeat waits 0.9 s for the delayed result)
Task 2: Ruling: CooldownBars test placed no enemy, but the sim only counts cooldown while a target is in range (GD) — test now places a Blue Slime; the bar holds still with nothing in range — cost if wrong: a player may read a frozen bar as a bug.
Task 2: Ruling: C4 (support highlights buffed neighbours) was already met by ItemDetailPanel.Show — no code change.
Task 2: Ruling: on Victory/Defeat the battle field stays up (no Battle.End) so the death dust plays before the 0.6 s-delayed result; Battle.End runs on the next Prepare/Bind — cost if wrong: lingering views behind the result.
Task 2: complete (commit 5dd66ef; EditMode 392/392, PlayMode 97/97, player GC gate 3/3)
Task 3: playtest — FullRun win, ShopRun win then a wave-5 loss on rerun; findings fixed: hit numbers fused across overlapping enemies (row stagger added), Play again covered the bag in View bag (moved above the bag), bot screenshots taken before the delayed result (bots wait 1 s, also capture view-bag).
Task 3: noted, not fixed: Mud/Kibble/Jar/Chicken/Rope still use procedural tiles (AI art paused on quota); DEV button sits behind the boss bar (dev builds only).
Final: review opus — 0 Critical, 1 Important, 9 Minor.
Final: fixed final-blow actor left standing behind the result (Sync once on the ending tick) — FinalBlow_LeavesNoStaleActor RED→GREEN, PlayMode 98/98, bots 2/2, evidence recaptured (minor #2 resolved: screenshots were stale).
Final: minor (deferred): cooldown bars are created lazily on the first battle frame (prewarm in OnPhaseChanged).
Final: minor (deferred): HUD Settings during battle also opens the pause modal behind it (double dim).
Final: minor (deferred): Settings opened during the 0.6 s result delay stays open under the result.
Final: minor (deferred): charge lean rotates the body but not the hit flash.
Final: minor (deferred): IsControl hard-codes item ids instead of reading slow/root/push stats.
Final: minor (deferred): no negative IMMUNE tests (tennis vs Ice Cube, water vs non-immune).
Final: minor (deferred): several IMMUNE texts from one splash can crowd out damage numbers.
Final: minor (deferred): _paused stays true when a test-stepped battle ends while paused.
Final: minor (deferred): a projectile in flight on the final tick stays frozen behind the result.

# M6b — deferred minors (branch `m6b/minor-fixes`, Windows machine, 2026-12-08)
Tests: `Tests/PlayMode/M6MinorTests.cs` (10), `Tests/EditMode/Presentation/ControlItemTests.cs` (2).
**NOT RUN**: this machine has no Unity 6000.0.71f1 (only 6000.0.69f1) and no Library/ — run EditMode + PlayMode + player GC gate before merging.
M6b: fixed: cooldown bars prewarmed in OnPhaseChanged right after Battle.Begin.
M6b: fixed: Settings over a paused battle hides the pause modal (one dim); closing brings the modal back if the battle was paused before.
M6b: fixed: Settings opened during the 0.6 s result delay is lifted above the result when it opens.
M6b: fixed: charge lean also rotates the hit flash (EnemyView.BodyLean/FlashLean for tests).
M6b: fixed: BattleView.IsControl reads slowDuration/rootDuration/pushDistance stats (public, EditMode-tested).
M6b: fixed: negative IMMUNE tests added (tennis vs Ice Cube, water vs Blue Slime).
M6b: Ruling: at most one IMMUNE label per sim tick (one splash = one label) — cost if wrong: a second control toy landing on the same tick says nothing.
M6b: fixed: _paused cleared whenever the phase leaves Battle.
M6b: fixed: toys still in flight on the final tick are hidden (BattleView.ClearProjectiles).
