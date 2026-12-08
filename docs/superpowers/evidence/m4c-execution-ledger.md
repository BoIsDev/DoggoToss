# SDD ledger — plan: docs/superpowers/plans/2026-12-08-m4c-kit-art.md
Pre-flight: T2/T3 consume T1 KitArt API; T3 UiSkin independent — consistent.
Task 1: complete (commits 7de6394..1018a16, tests: tools/run-tests.sh → total="369" passed="369" failed="0" )
Task 2: Ruling: kit items/enemies cropped to the kit's contentBounds in the import script — a square 512 canvas shrank 2x1 toys to half size — none.
Task 2: complete (commits 1018a16..4f3d000, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="63" passed="61" failed="0" )
Task 3: complete (commits 4f3d000..a626aee, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="67" passed="65" failed="0" )
Task 4: both bots won full runs with kit art; no new defects beyond the three fixed in Task 3 (card icon overlap, see-through panels, coin contrast). Ruling: toys without kit art keep their coloured tiles + names — tells the player which art is placeholder — cost: mixed look until the team draws the 5 missing toys.
Task 4: complete (commits a626aee..851bee7, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="67" passed="65" failed="0" )
Final review: opus reviewer, no Critical, 1 Important.
Final: fixed stash drop preview hidden by the panel backing (also placeholder shop-card tint) — Stash_HighlightShowsOverPanel RED→GREEN, suite 373/373 + 67/67.
Final: fixed (re-graded from Minor) first-sight enemy texture load + silhouette mid-battle — BattleStart_PrewarmsWaveEnemyArt RED→GREEN.
Final: minor (deferred): missing-kit fallback re-tries Resources.Load every frame (HasKitDoggo/Ground) — only when kit files are absent.
Final: minor (deferred): projectiles always use rank-1 art.
Final: minor (deferred): unreadable kit enemy would flash a procedural silhouette of another shape.
Final: minor (deferred): non-multiple-of-4 texture sizes; no GUI sprite atlas (M5).
Final: minor (deferred): import script has no per-file hash check; Pillow not pinned.
Final: minor (deferred): Button press colour only tints the frame of skinned cards.
Final: Ruling: importer 9-slice borders are wider than the kit's nineSlice hints — renders correctly in screenshots — cost: corners a little rounder on very wide rects.
