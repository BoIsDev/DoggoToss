# M4b — Tutorial & Settings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** First-run 3-step tutorial with Skip, and a persisted settings panel (music/SFX volume, Reduce Motion, replay tutorial).
**Architecture:** Pure `GameSettings` + `TutorialFlow` in Core (EditMode-tested); thin uGUI views built in code; PlayerPrefs store.
**Tech Stack:** Unity 6000.0.71f1, uGUI legacy Text, NUnit.
**Spec:** `docs/superpowers/specs/2026-12-07-m4b-tutorial-settings-design.md`

## Global Constraints
- Branch `m4b/tutorial-settings`; English commits + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`; repo identity `baodev183@gmail.com`.
- No new packages. Tutorial never blocks input. Defaults Music 0.3, SFX 0.7, ReduceMotion off. Volume step 0.1, clamp [0,1].
- PlayerPrefs keys: `dt.music`, `dt.sfx`, `dt.reduceMotion`, `dt.tutorialDone`. Tests must reset them (no leaking state between tests).

## Review Focus
1. **Player does step 2/3 before step 1** (opens a shop card first, or moves Water before tutorial shows) — flow must not get stuck; jumps when conditions already hold. → Task 1 `Notify_SkipsAheadWhenAlreadySatisfied`.
2. **Water sold/merged away during step 1** — tutorial still finishable (Skip always visible). → Task 4 `Skip_HidesAndNeverReturns`.
3. **Settings opened mid-battle then closed** — battle paused while open, resumes only if it was not paused before. → Task 3 `SettingsInBattle_PausesAndRestores`.
4. **Corrupt/out-of-range PlayerPrefs** (e.g. music 7.5) — clamped, no exception. → Task 1 `Load_ClampsOutOfRange`.
5. **Play again / scene reload** — tutorial not shown again after Done; settings re-applied. → Task 4 `TutorialDone_NotShownOnNextRun`, Task 2 `Settings_SurviveSceneReload`.

---
### Task 1: Core settings + tutorial flow
Files: `Core/Meta/{GameSettings,ISettingsStore,TutorialFlow}.cs`; Tests `Tests/EditMode/Meta/{GameSettingsTests,TutorialFlowTests}.cs`.
Produces: `GameSettings { float MusicVolume; float SfxVolume; bool ReduceMotion; bool TutorialDone; static GameSettings Load(ISettingsStore); void Save(ISettingsStore); }`, `ISettingsStore`, `TutorialStep`, `TutorialFlow { TutorialStep Step; void Notify(bool bagHasWater, bool shopDetailOpen, bool battleStarted); void Skip(); bool IsDone; event Action Finished; }`.
- [ ] Tests (defaults, step rounding, clamp, round-trip, order, skip-ahead, skip, no regress) FAIL → implement → PASS → commit `feat(meta): settings model and tutorial flow`.

### Task 2: Persistence + apply
Files: `Presentation/Meta/PlayerPrefsStore.cs`; Modify `Bootstrap`, `AudioPlayer` (apply volume live to playing music); Test PlayMode `SettingsTests.cs`.
Produces: `Bootstrap.Settings` (loaded once in Awake, applied to `AudioPlayer.SfxVolume/MusicVolume`, `Juice.ReduceMotion`), `Bootstrap.ApplySettings()` + `SaveSettings()`.
- [ ] `Settings_SurviveSceneReload` FAIL → implement → PASS → commit `feat(meta): persist and apply settings`.

### Task 3: Settings panel
Files: `Presentation/Meta/SettingsPanel.cs`; Modify `HudView` (⚙ button "Settings"), `RunScreen`; Test PlayMode `SettingsTests.cs`.
Produces: `SettingsPanel` with buttons `MusicDown/MusicUp/SfxDown/SfxUp/ReduceMotion/ReplayTutorial/Close`, labels; opening in Battle pauses, closing restores previous pause state.
- [ ] `SettingsButtons_ChangeAndSave`, `SettingsInBattle_PausesAndRestores` FAIL → implement → PASS → capture screenshot → commit `feat(ui): settings panel`.

### Task 4: Tutorial overlay
Files: `Presentation/Meta/TutorialOverlay.cs`; Modify `RunScreen`/`Bootstrap`; Test PlayMode `TutorialTests.cs`.
Produces: bubble text per step, pulsing highlight frame over target (water view → bag, shop row, Battle button), Skip button; non-raycast except Skip.
- [ ] `Tutorial_FirstRun_ThreeSteps`, `Skip_HidesAndNeverReturns`, `TutorialDone_NotShownOnNextRun`, `ReplayTutorial_ShowsAgain` FAIL → implement → PASS → screenshots → commit `feat(ui): first-run tutorial`.

### Task 5: Playtest & fix
- [ ] Bots: FullRun follows tutorial, ShopRun taps Skip; run both, read screenshots, fix with tests → commit `fix(ui): playtest findings`.

### Task 6: Review & handoff
- [ ] Both suites green; final review (fresh reviewer, opus) → fix Critical/Important; ledger → `docs/superpowers/evidence/m4b-execution-ledger.md`; prompt §0 + Nhật ký (next: M5); merge `main`, push.
