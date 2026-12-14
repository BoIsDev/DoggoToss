# M47 Default 2x + Calmer Gaits Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Battles start at 2x, legged enemies and the fish step at about half their M46b rate, and the ice cube hops like a slime on new Flow frames.

**Architecture:** `RunScreen.Speed` defaults to 2f (the existing button cycle 2 → 4 → 1 → 2 is unchanged). `EnemyGait.Rate` gets the new table. The ice cube's walk/attack frames are redrawn in Flow and cut by `process_enemies.py`, run for that one enemy only.

**Tech Stack:** Unity 6000.0.71f1, NUnit (EditMode/PlayMode), Python 3 + numpy/PIL/scipy, Google Flow.

**Spec:** `docs/superpowers/specs/2026-12-14-m47-default-2x-gaits-design.md`

## Global Constraints

- Sim balance untouched: no change to enemy move speed, wave timing or the economy report.
- Slime (B/R/P/p) rate stays 1.6; the bat keeps its frames and timing.
- Commits as BoIsDev (`baodev183@gmail.com`, repo-local config).

## Review Focus

- A run resumed from a save still starts its battle at 2x (Speed lives on RunScreen, not in the save) — covered by the default test.
- Tied enemies still freeze and slowed ones still step slower — existing `EnemyGaitTests` keep passing.
- Charging boar still steps faster (×1.8 gait speed) — unchanged code path.
- Ice cube still shows IMMUNE and has frames loaded (`HasEnemyFrames('I')`) after the redraw — existing KitArt tests.
- Only the ice cube's PNGs change when the script runs on a Mac without the other raw sheets.

---

### Task 1: Default 2x

**Files:** Modify `Assets/_Game/Scripts/Presentation/RunScreen.cs` (`Speed` initial value 2f), `HudView.cs` (initial label "2x"). Test: add `Battle_StartsAt2x` to `Assets/_Game/Tests/PlayMode/BattleJuiceTests.cs`.

- [ ] Write `Battle_StartsAt2x`: after the run screen is set up, `Assert.That(_run.Speed, Is.EqualTo(2f))`; tapping Speed gives 4f, then 1f, then 2f.
- [ ] Run it, see it fail (Speed is 1).
- [ ] Set the default; label "2x".
- [ ] Run BattleJuiceTests + M7RestTests, pass. Commit.

### Task 2: Gait rates for 2x

**Files:** Modify `Assets/_Game/Scripts/Presentation/EnemyGait.cs` (`Rate`). Test: `Assets/_Game/Tests/EditMode/Presentation/EnemyGaitTests.cs`.

- [ ] Add `Rates_TunedFor2x`: Slime 1.6, Monkey 1.1, Chicken 1.6, Raccoon 1.0, Boar 1.3, Turtle 0.45, King 0.5, Fish 1.2, Ice 1.2 (within 1e-4).
- [ ] Run, fail. Change the table. Run EnemyGaitTests, pass (turtle still slowest; chicken ties the slime for fastest). Commit.

### Task 3: Ice cube redrawn (Flow)

**Files:** `tools/kit/flow/process_enemies.py` (optional enemy-code arguments: only those are processed), `ice-cube-walk-1..6(.flash).png`, `ice-cube-attack-1..4(.flash).png`, `KitArt.FrameBoxes['I']`, prompts in `docs/superpowers/specs/2026-12-13-m46-enemy-frames-flow-prompts.md`.

- [ ] Add the filter: `python tools/kit/flow/process_enemies.py I` processes only the ice cube (and skips the bat).
- [ ] In Flow (user signed in), draw one 2720x1530 sheet from the ice cube's picture: top row 6 walk frames hopping like the slime (squash, stretch up, top, fall, land squash, settle), no legs; bottom row the 4-frame body-slam attack. Save as `raw/enemies/ice-a.png` (take name `ice-a` kept).
- [ ] Run the script for I with hop share 0.45; check `preview-enemies.png`; paste the printed `FrameBox('I', …)` into KitArt.
- [ ] Update the prompt section for the ice cube. Commit.

### Task 4: Verify and ship

- [ ] EditMode + PlayMode full runs pass; restore any evidence images the tests re-render.
- [ ] Build Mac (`BuildTool.MacDev`), user plays; regenerate the flipbook if the capture test exists.
- [ ] Log in `docs/DoggoToss_BuildPrompt.md` §14 + handoff line; merge to main.
