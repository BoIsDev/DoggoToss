# M6 — Gameplay fidelity Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make every weapon/enemy behaviour visible as the GD describes, and finish the GD 9 UI items (pause modal, result view bag, support highlight).
**Architecture:** View-only changes driven by existing sim events/flags; new pooled `RingFx`; `PauseModal`; small `PrepareScreen` helpers.
**Tech Stack:** Unity 6000.0.71f1, uGUI, NUnit. **Spec:** `docs/superpowers/specs/2026-12-08-m6-gameplay-fidelity-design.md`

## Global Constraints
- Branch `m6/gameplay-fidelity`; English commits + Co-Authored-By; repo identity `baodev183@gmail.com`. No sim change. 0-GC gate (player) stays green. User asked to batch: one test batch, one implementation batch, one verification run.

## Review Focus
1. Pause modal while battle ends / Play again → no stuck paused state. → `PauseModal_RestartConfirms_ResumeContinues`.
2. Result delay vs Play again pressed early / phase change during delay. → `Result_AppearsAfterDust_ViewBag`.
3. Support highlight cleared when detail closes or item moves. → `SupportSelected_HighlightsBuffedNeighbours`.
4. Effects never allocate per frame. → player `Battle_ZeroGcPerFrame`.
5. IMMUNE only for control items vs immune enemies (not damage-only hits). → `ControlOnIceCube_ShowsImmune`.

### Task 1: Tests (all M6 behaviours) — RED
### Task 2: Implementation (A1–A5, B1–B3, C1–C4) — GREEN, suites + player gate
### Task 3: Playtest a few runs, batch-fix, review & merge
