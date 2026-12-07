# SDD ledger — plan: /Users/bao.nguyen/Documents/GitHub/DoggoToss/docs/superpowers/plans/2026-12-07-m1-data-inventory.md

Pre-flight: Interfaces chain is linear (T2→T3→T4→T5→T6; T3→T7; T4,T5,T6,T7→T8→T9). Checked: T5 consumes BackpackGrid.OverlappedUids/CanPlace(ignoreUid) from T4 — match. T8 tests need test asmdef → Presentation reference (T1 lists Core/Data/Editor only) — Ruling: add Presentation reference to test asmdef in T8 — plan text in T8 already says so — none.
Note: executing on branch m1/data-inventory in main checkout (no worktree) — Unity Library/ per worktree is costly — low risk.
Task 1: Ruling: packages pinned directly in Packages/manifest.json (URP 17.0.3, inputsystem 1.19.0, test-framework 1.6.0, ugui 2.0.0, 2d.sprite 1.0.0 from the 6000.0.71 bundle/2D template) instead of Client.AddAndRemove in ProjectSetup — async PM calls do not finish under -batchmode -quit — cost if wrong: a version bump later
Task 1: Ruling: removed com.unity.multiplayer.center default package — unused — none
Task 1: complete (commits bf18319..40b99ed, tests: tools/run-tests.sh → total="1" passed="1" failed="0" )
Task 2: Ruling: ItemKind and TargetMask share one file Enums.cs; Cell also gets operator - and ==/!= — needed by drag math (T9) and tests — none
Task 2: complete (commits 40b99ed..1b10229, tests: tools/run-tests.sh → total="14" passed="14" failed="0" )
Task 3: complete (commits 1b10229..ddf6e7d, tests: tools/run-tests.sh → total="59" passed="59" failed="0" )
Task 4: Ruling: RunState gets public ctor RunState(BalanceDef) (start coins/HP from Economy) and Coins/Hp public setters — plan named the type but not its ctor; tests and later shop/combat need it — none
Task 4: Ruling: CreateItem(def, level>1) sets Invested = Price × 2^(level-1) (cost of the L1 copies it represents) — keeps sell value consistent if anything spawns a higher-level item — only debug uses level>1 in M1
Task 4: complete (commits ddf6e7d..3ced73a, tests: tools/run-tests.sh → total="72" passed="72" failed="0" )
Task 5: Ruling: Preview on a bag anchor covering exactly one item of a DIFFERENT type reports Overlap (not NotMergeable); same type different level → NotMergeable; same type L4 → MaxLevel — player sees "overlap" for unrelated items — cosmetic only
Task 5: Ruling: StashAt(slot) out of range → OutOfBounds; added test helper InventorySnapshot + extra tests (OutOfBounds, UnknownItem, Self merge, DifferentType, two-item overlap, Changed event) — tighter coverage — none
Task 5: complete (commits 3ced73a..65ce2af, tests: tools/run-tests.sh → total="97" passed="97" failed="0" )
Task 6: Ruling: "strongest Biscuit / strongest Jar" implemented as max per stat across sources — identical to picking the highest-level source because each support's stats rise monotonically with level — would differ only if a future support had a non-monotonic stat
Task 6: complete (commits 65ce2af..4797ee8, tests: tools/run-tests.sh → total="105" passed="105" failed="0" )
Task 7: Ruling: EnemySO stores code as string (Unity cannot serialize char); DataImporter also exposes DataRoot const for the idempotency test; level stats serialized sorted by key — deterministic asset text — none
Task 7: complete (commits 4797ee8..8f5f10e, tests: tools/run-tests.sh → total="107" passed="107" failed="0" )
Task 8: Ruling: no prefabs — UI is built procedurally by PrepareScreen/UiFactory, scene builder only wires Camera/EventSystem/Canvas/Bootstrap — fewer serialized assets to break, rough UI is replaced in M4 — none
Task 8: Ruling: legacy UnityEngine.UI.Text (LegacyRuntime.ttf) instead of TextMeshPro — TMP Essential Resources need an interactive import; M4 switches to TMP with real fonts — cosmetic
Task 8: Ruling: added LayoutMath.BackpackCell/StashCell/StackHeight + constants and tests for height-capped layout and >=44px targets — plan only fixed CellSize/ItemRect; needed so wide/short screens never cut the Supplies bar — none
Task 8: Ruling: manual Play-mode check replaced by Editor/PrepareCapture rendering the scene to PNG (1080x1920 + 1170x2532) — reproducible evidence without a GUI session; real touch check stays in Task 9/10 manual list — capture is edit-mode, so runtime-only issues (SafeArea on device) are not covered
Task 8: complete (commits 8f5f10e..ee66abd, tests: tools/run-tests.sh → total="112" passed="112" failed="0" )
Task 9: Ruling: drop zones are judged at the floating piece point (Supplies also by finger, stash also by finger when the piece is outside the 4x4 grid) and lift reduced from ~1 cell (spec 5.6) to 0.4 cell — with a 1-cell lift the bottom bag row was unreachable (found by PlayMode test Drag_WaterFromStash_ToEmptyBagCell) — finger may partly cover the piece; retune in M4 on device
Task 9: Ruling: DragMath.ResolveTarget gained fingerSlot parameter (6 args) — needed for the fallback above — none
Task 9: Ruling: added PlayMode test assembly + 9 drag tests driving DragController with real screen points, and tools/run-tests.sh PLATFORM=PlayMode — replaces most of the hand checklist since this session cannot use the Game view — DragController itself was written before these tests (plan specified manual verification), so its first version is not test-first
Task 9: Ruling: ItemPalette.ShortName/Percent + per-edge borders — screenshot showed Biscuit labelled "Bone", detail text overflowing, seams inside multi-cell items — none
Task 9: complete (commits ee66abd..347233f, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="9" passed="9" failed="0" )
Final: fixed tests overwrote committed v1 balance assets — Rebuild_ToTempRoot_DoesNotTouchCommittedAssets RED(compile: no RebuildV1(root))→GREEN, suite 126/126
Final review: opus subagent — 0 Critical, 2 Important, 8 Minor; verdict "ready to merge with fixes"
Final: fixed OS-cancelled touch executed as a drop (could sell an item) — OsCancelledTouch_OverSupplies_DoesNotSell RED(compile: End has no cancelled param)→GREEN, PlayMode 10/10, EditMode 126/126
Final: Ruling: cancel detection in ItemInput reads Touchscreen touch phase by ExtendedPointerEventData.touchId — the controller contract is tested, the phase lookup itself is not (needs InputTestFixture or a device) — if Unity reports cancel differently the old risk remains until device test in M4
Final: minor (deferred): Reset (debug) during an active drag locks item input; Bind should Cancel the drag and Cancel/End should tolerate a destroyed view
Final: minor (deferred): detail/debug panels can overlap the top bag row on 16:9-with-bars and 3:4 screens; reserve field height in LayoutMath.BackpackCell
Final: minor (deferred): Refresh during a drag (second finger on a debug button) snaps the dragged piece home
Final: minor (deferred): merge compares ItemDef by reference, spec says by Id
Final: minor (deferred): RunState.Coins setter and BackpackGrid/Stash mutators are public; make internal + InternalsVisibleTo tests
Final: minor (deferred): weak tests — Drag_BoneOntoOwnPosition_Stays passes on rejection too; PlayMode bypasses EventSystem/ItemInput; invariant test never asserts that merges/sells actually happened; TouchTargets_AtLeast44 cannot fail
Final: minor (deferred): Preview allocates (HashSet/List) every drag event — M5 GC pass
Final: minor (deferred): detail panel shows "Size 2×2" for the L-shaped Bone
Post-review: fixed deferred minor "detail/debug panels overlap top bag row on 16:9-with-bars and 3:4" — LayoutMath.Compute reserves field height; PrepareLayoutTests (5 screen sizes) RED(compile)→GREEN; tablet capture m1-prepare-tablet-1536x2048.png
Post-review: fixed deferred minor "Reset during an active drag locks item input" — Bind cancels the drag, Cancel/Clear/OnDisable tolerate destroyed views; ResetRunDuringDrag_CancelsDrag_AndInputStillWorks RED(Expected False but was True)→GREEN; EditMode 132/132, PlayMode 11/11
