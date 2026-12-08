# M5a — Optimize & QA Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Zero per-frame GC in battle, mobile build config + atlases, buildable APK/Xcode export, 30-seed balance report, GD 10.1 checklist mapped to tests.
**Architecture:** PlayMode GC gate using `UnityEngine.Profiling.Recorder`; Editor `BuildConfig`/`BuildTool`; import script generates silhouettes; EditMode report writers.
**Tech Stack:** Unity 6000.0.71f1 (Android module + SDK/NDK/JDK), NUnit, Python/Pillow.
**Spec:** `docs/superpowers/specs/2026-12-08-m5a-optimize-qa-design.md`

## Global Constraints
- Branch `m5a/optimize-qa`; English commits + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; repo identity `baodev183@gmail.com`.
- No gameplay/balance change. `Builds/` git-ignored. Close Unity Editor before batch runs.

## Review Focus
1. **GC gate must be able to fail** — a deliberate per-frame allocation makes it red. → Task 1 `GcProbe_DetectsAllocation`.
2. **Crit/boss/many-hit frames** allocate nothing (hit numbers, banners, audio, particles). → Task 1 `Battle_ZeroGcPerFrame`.
3. **Atlased sprites still load by path** (Resources) and the hit flash still works without readable textures. → Task 2 `KitArt_WorksFromAtlas`, existing KitArt tests.
4. **Build settings survive** a fresh checkout (applied by script, asserted by test). → Task 3 `BuildConfig_MatchesPrompt`.
5. **Checklist rows without a test** get one (e.g. raccoon never makes coins negative, restart clears state). → Task 5.

---
### Task 1: Zero-GC battle
Files: Test PlayMode `PerformanceTests.cs`; fix allocators in `Presentation/*`.
- [ ] `GcProbe_DetectsAllocation`, `Battle_ZeroGcPerFrame` RED → remove allocations → GREEN → commit `perf: zero GC per battle frame`.
### Task 2: Textures and atlases
Files: `tools/kit/import_kit.py` (flash PNGs), `Editor/KitImporter.cs`, `Editor/AtlasBuilder.cs`, `KitArt`; Tests EditMode `AtlasTests`.
- [ ] Tests RED → implement → GREEN → screenshots unchanged → commit `perf: sprite atlases, compressed non-readable kit textures`.
### Task 3: Build config and tool
Files: `Editor/BuildConfig.cs`, `Editor/BuildTool.cs`, `Bootstrap` (targetFrameRate), `.gitignore`; Test EditMode `BuildConfigTests`.
- [ ] Tests RED → implement → GREEN → run AndroidDev + AndroidRelease + ExportIos, record sizes → commit `build: mobile config and batch build tool`.
### Task 4: Balance report (30 seeds)
Files: Test EditMode `BalanceReportTests.cs` → `docs/superpowers/evidence/m5-balance-report.md`.
- [ ] Test writes report and asserts GD 8 targets → commit `test: 30-seed balance report`.
### Task 5: Checklist 10.1
Files: `docs/superpowers/evidence/m5-checklist-10-1.md`; missing tests.
- [ ] Map each row → tests; add missing tests (RED→GREEN or proven-already) → commit `test: GD 10.1 checklist`.
### Task 6: Perf report, review & handoff
- [ ] Explicit perf report test → evidence; suites green; final review (opus); ledger `m5a-execution-ledger.md`; prompt §0 + Nhật ký (next: M5b on device); merge `main`, push.
