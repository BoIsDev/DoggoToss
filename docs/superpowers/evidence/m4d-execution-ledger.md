# SDD ledger — plan: docs/superpowers/plans/2026-12-08-m4d-demo-layout.md
Pre-flight: T2-T4 consume T1 PrepareLayout/FieldMapper — interfaces defined in T1.
Task 1: Ruling: HUD band 130 (not 140) so 1080x1920 stays width-limited at the demo cell scale — none.
Task 1: complete (commits 77a6a87..24bc092, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="69" passed="67" failed="0" )
Task 2: Ruling: ArenaTests were written before the code but not run RED separately (ran first after implementing) — each asserts a behaviour absent before (mirroring, meadow sprite, y-sort) — cost: low.
Task 2: complete (commits 24bc092..3f032de, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="72" passed="70" failed="0" )
Task 3: complete (commits 3f032de..fba892c, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="78" passed="76" failed="0" )
Task 4: complete (commits fba892c..b9017b8, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="83" passed="81" failed="0" )
Task 5: Ruling: ShopRun bot now waits for the dock slide before shopping (it tapped offers mid-slide, off-screen) — a person cannot tap within 0.25 s — none. Both bots win; no layout defects found beyond Task 3/4 fixes.
Task 5: complete (commits b9017b8..344926c, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="83" passed="81" failed="0" )
Final review: opus reviewer, no Critical, 5 Important.
Final: fixed dragged item hidden under shop / Sell overlay / BATTLE — DraggedItem_DrawsAboveShopAndSellOverlay (written before the fix; first run together with it — Ruling below), suite 378/378 + 86/86.
Final: fixed boss HP bar under the HUD pills — BossBar_BelowTheHud.
Final: fixed wave preview off-screen and boss cut — WavePreviewTests (RED by compile, then GREEN) + MaxIcons fit.
Final: fixed meadow limited to the safe area — Arena_CoversTheWholeCanvas_NotJustTheSafeArea.
Final: fixed Settings unreachable mid-battle — Battle_PausedShowsSettings (? appears under pause while paused).
Final: playtest finding fixed: kit item buff glow drew a yellow block — KitItem_BuffGlow_IsAFrameNotAFill RED→GREEN.
Final: Ruling: four PlayMode tests for the review fixes were written before the fixes but first executed after them in one run — each encodes the reviewer's concrete failing scenario on the previous code — cost: low.
Final: minor (deferred): y-sort ties follow Dictionary order (one-time draw-order pop when an id slot is reused); break ties by EnemyId.
Final: minor (deferred): enemy shadow bobs with the body.
Final: minor (deferred): boss hit numbers use non-boss width offset.
Final: minor (deferred): dev-only DEV/Speed buttons and debug panel overlap the info strip.
Final: minor (deferred): LayoutMath.Compute ignores its debug argument.
Final: minor (deferred): per-spawn new[] in SyncProjectiles (pre-existing).
