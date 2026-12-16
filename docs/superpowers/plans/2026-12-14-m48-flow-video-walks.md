# M48 Flow-video walks Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Cut the walks of 8 enemies from Google Flow videos, show them on a local review page, and put only the approved ones into the game.

**Architecture:** A Swift script decodes a Flow clip into PNG frames (AVFoundation, no install). A Python script finds the loop and runs the existing cut-out and shared-box steps from `process_enemies.py`. It writes candidates plus a `manifest.json` for a static review page. A tiny local server serves the page and saves the user's choices to `approvals.json`. Approved enemies are then copied into `Resources/Kit/Enemies` and `KitArt.FrameBoxes`.

**Tech Stack:** Swift (AVFoundation), Python 3 venv (numpy, scipy, Pillow), plain HTML/JS, Unity 6000.0.71f1 tests.

**Spec:** `docs/superpowers/specs/2026-12-14-m48-flow-video-walks-design.md`

## Global Constraints

- Redone: M, C, Q, O, T, K, F, I. Slimes and bat untouched. Every attack keeps its current 4 frames.
- Nothing goes into `Assets/` before the user approves that enemy on the review page.
- Battles stay at 2x (M47). Commits use the BoIsDev identity (repo-local `baodev183@gmail.com`).
- Raw clips live in the gitignored `tools/kit/flow/raw/enemies/` as `<name>-walkvid-a.mp4`.

## Review Focus

- A clip whose camera drifts or zooms: frames must still share one ground line and centre (the per-frame body centre and ground from `process_enemies.py` handle it). Checked on the review page.
- A clip with no clean loop: `find_loop` must still return the best pair and report its error so a bad loop is visible (test `test_find_loop_reports_error`).
- Approvals posted twice or for one enemy only: `approvals.json` merges per code (test `test_post_merges_codes`).
- The page opened with no candidates for an enemy: its card shows "chưa có" instead of breaking the rest.
- Frame count change: `KitArt.WalkFrameCount` must match the files present (existing EditMode art tests cover it).

---

### Task 1: Frames from a clip, and the loop

**Files:**
- Create: `tools/kit/flow/video_frames.swift`, `tools/kit/flow/process_walk_videos.py`, `tools/kit/flow/test_process_walk_videos.py`

**Interfaces:**
- Produces: `swift video_frames.swift <clip.mp4> <out_dir> <fps>` writes `f000.png…`.
- Produces: `find_loop(frames: list[np.ndarray], min_len=8, max_len=16) -> tuple[int, int, float]` (start, end exclusive, error).
- Produces: `python process_walk_videos.py [codes...]` writes `tools/kit/flow/review/candidates/<code>/walk-<n>.png` and updates `tools/kit/flow/review/manifest.json` (`{code: {"name", "frames", "box": [w, h], "loop_error"}}`).

- [ ] Step 1: test `test_find_loop_finds_period`: 30 synthetic frames with period 10 → end − start == 10, error < 1e-6. Test `test_find_loop_reports_error`: random frames → error > 0.
- [ ] Step 2: run `venv/bin/python -m unittest tools/kit/flow/test_process_walk_videos.py`, expect FAIL (no module).
- [ ] Step 3: implement `find_loop` (mean absolute difference on downscaled grey frames, over every pair with length in range). Implement the video → candidates path, reusing `cut_background`, `remove_watermark` (only when the clip size matches) and the shared-box placement from `process_enemies.py`.
- [ ] Step 4: tests pass.
- [ ] Step 5: commit.

### Task 2: Review page

**Files:**
- Create: `tools/kit/flow/review/index.html`, `tools/kit/flow/review_server.py`, `tools/kit/flow/test_review_server.py`

**Interfaces:**
- Consumes: `review/manifest.json`, `review/candidates/<code>/walk-<n>.png`, current game frames `Assets/_Game/Resources/Kit/Enemies/<name>-walk-<n>.png`.
- Produces: `python review_server.py [port=8770]` serves `review/` and `/game/` (the game frames). `POST /approvals` with `{code: {"status": "approved"|"redo", "note": str}}` merges into `review/approvals.json`.

- [ ] Step 1: test `test_post_merges_codes`: post M approved, then C redo → the file holds both.
- [ ] Step 2: run it, expect FAIL.
- [ ] Step 3: implement the server and the page. One card per enemy: old and new loops side by side at the game rate (frames/sec = `EnemyGait.Rate` × 2 for the 2x battle × walk frames ÷ steps), 1x / 2x toggle, pause and step, a frame strip, the Duyệt / Làm lại buttons and a note box.
- [ ] Step 4: test passes. Open the page in the Browser pane and check that one card plays.
- [ ] Step 5: commit.

### Task 3: Flow clips for the 8 enemies

- [ ] Step 1: in the Flow project, for each enemy make a video from its current picture. Prompt: style line from the M46 prompt spec, plus "walking in place, side view facing right, camera locked, plain white background, seamless walk cycle". The fish wiggles; the ice cube hops like a slime, with no legs.
- [ ] Step 2: save each as `raw/enemies/<name>-walkvid-a.mp4` (via the local form-post receiver used in M47).
- [ ] Step 3: run `process_walk_videos.py`, open the review page, and look at every card. Remake a clip if the camera or background drifts.
- [ ] Step 4: add the prompts to the spec; commit the scripts and the spec (not the raw clips).

### Task 4: User approval (gate)

- [ ] Step 1: the user reviews on the page. Read `approvals.json`; redo the "redo" ones (Task 3) until every enemy is approved or set aside.

### Task 5: Into the game

**Files:**
- Modify: `Assets/_Game/Resources/Kit/Enemies/<name>-walk-*.png` (+ `-flash`), `Assets/_Game/Scripts/Presentation/Art/KitArt.cs` (`FrameBoxes`), `Assets/_Game/Scripts/Presentation/EnemyGait.cs` only if a loop needs another rate.

- [ ] Step 1: write the approved frames and white flash copies. Delete walk files beyond the new count. Update the FrameBox lines that the script prints.
- [ ] Step 2: full EditMode + PlayMode run. Restore re-rendered evidence images.
- [ ] Step 3: Mac build for the playtest. Log in BuildPrompt §14 and the handoff. Commit, then ask before merging.
