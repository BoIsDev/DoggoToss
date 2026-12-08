# M4d — Demo Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Match the GD demo's screen: fixed meadow arena, mirrored depth-sorted actors, floating HUD, sliding dock with Supplies-as-shop.
**Architecture:** Pure geometry in `LayoutMath`/`FieldMapper`/`ArenaBackground` (EditMode-tested), uGUI views re-laid out.
**Tech Stack:** Unity 6000.0.71f1, uGUI, NUnit.
**Spec:** `docs/superpowers/specs/2026-12-08-m4d-demo-layout-design.md`

## Global Constraints
- Branch `m4d/demo-layout`; English commits + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; repo identity `baodev183@gmail.com`.
- Backpack stays 4×4. No sim/gameplay change. Demo constants copied verbatim (§2 of spec). No per-frame allocation in sorting/HUD.
- Close Unity Editor before batch tests.

## Review Focus
1. **Short/wide screens** (tablet 3:4, 9:21, 1080×1500) — dock + info strip fit, no overlap, cells ≥ 44. → Task 1 `Compute_DockFitsAndNeverOverlaps`.
2. **Arena stays put across phases** — background and Doggo identical before/after Battle/Prepare. → Task 3 `PhaseChange_ArenaDoesNotMove`.
3. **Drop on a shop offer** sells (Supplies is the drop zone), tapping an offer still opens detail. → Task 3 `DropOnShop_Sells`.
4. **Many enemies in one lane** — sorting by y never allocates or flickers (stable on ties). → Task 2 `Actors_SortedByFeetY_Stable`.
5. **Detail panel / tutorial bubble** live in the info strip, never over the backpack. → Task 4 `DetailAndBubble_StayInInfoStrip`.

---
### Task 1: Layout math
Files: `Presentation/LayoutMath.cs`, `Presentation/FieldMapper.cs`, `Presentation/ArenaBackground.cs`; Tests `LayoutMathTests`, `PrepareLayoutTests`, `FieldMapperTests`, `ArenaBackgroundTests`.
- [ ] Rewrite tests for new geometry FAIL → implement → PASS → commit `feat(layout): demo dock and arena geometry`.

### Task 2: Arena and actors
Files: `BattleView`, `EnemyView`, `RunScreen` (arena background), `tools/kit/import_kit.py` (+ meadow-map, play/help/control icons), `KitArt`; Test PlayMode `ArenaTests`.
- [ ] Tests (mirrored enemies, feet anchoring, y-sort, Reduce Motion no bob) FAIL → implement → PASS → screenshots → commit `feat(arena): demo meadow, mirrored depth-sorted actors`.

### Task 3: Dock
Files: `BackpackView`, `StashView`, `SuppliesZone`, `ShopView`, `RunScreen`, `PrepareScreen`, `DragController`; Test PlayMode `DockTests`.
- [ ] Tests (shop inside Supplies, drop on shop sells, labels, arena fixed across phases, Battle ▶) FAIL → implement → PASS → screenshots → commit `feat(ui): demo dock with Supplies shop`.

### Task 4: HUD and info strip
Files: `HudView`, `RunScreen`, `ItemDetailPanel`, `Meta/TutorialOverlay`; Tests PlayMode `HudStripTests`.
- [ ] Tests (HUD pills fit, preview icons, detail/bubble in strip) FAIL → implement → PASS → screenshots (1080×1920, tablet) → commit `feat(ui): floating HUD and wave strip`.

### Task 5: Playtest & fix
- [ ] Both bots, compare screenshots with the demo, fix with tests → commit `fix(ui): playtest findings`.

### Task 6: Review & handoff
- [ ] Suites green; final review (opus) → fix Critical/Important; ledger `docs/superpowers/evidence/m4d-execution-ledger.md`; prompt §0 + Nhật ký; merge `main`, push.
