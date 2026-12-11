# M39 — Bat: frame-by-frame flight + dash skill (level 3+) · Design

- **Date:** 2026-12-11.
- **User:**
  - Use the bat images made in Google Flow.
  - The bat has two modes: normal flight uses the frame-by-frame animation; at a set position it uses its skill and dashes in.
  - Levels 1–2: the skill is locked. Levels 3+: unlocked.
  - The 4 skill frames go from the wind-up to the dash.
- **Art (Flow, downloaded to `tools/kit/flow/raw/bat`):**
  - `fly_1..6`: the flight loop.
  - `windup`: the bat coils back.
  - `dash_1`, `dash_2`: the dash, with a purple wind trail.
  - `brake`: the bat stops, wings forward.
  - `single`: the collection / preview picture.
- **Status:** waiting for the user's approval.

## 1. Behaviour (sim, deterministic)

The new skill is `EnemySkill.DashOnce`. Only bats in levels 3+ have it: `Levels.Build` gives those levels a bat def that carries the flag. In levels 1–2 bats only fly.

| Phase | When | Movement | Can be hit |
|---|---|---|---|
| Fly | until progress p ≥ 0.40 | normal speed | yes |
| Wind-up | 0.45 s | stops in place (the telegraph) | yes, a window for the player |
| Dash | 0.50 s | speed ×3.0 | yes |
| Brake | 0.25 s | speed ×0.3 | yes |
| Fly | after the brake | normal; the dash is used once | yes |

- Control (stun, root) during the wind-up or the dash cancels the skill, as it does for the boar today; a slow does not cancel it but slows the dash (×3 × slow), like the boar's charge. Push and pull do not move flyers. A cancelled dash is used up (review M39).
- The numbers sit in `CombatDef` (`BatDashAtP` and the others) so they can be tuned.
- After the dash the economy report runs again, and levels 3–5 are retuned if they leave their bands.

## 2. Look (presentation)

- **Every level:** the bat flies on the 6 frames in a loop at about 12 fps. Each bat starts on a different frame, so a group does not flap in sync.
- **Level 3+ skill:**
  - Wind-up: the `windup` frame, plus a red "!" over the head and a small shake.
  - Dash: `dash_1` and `dash_2` alternate every 0.08 s, with a whoosh sound.
  - Brake: the `brake` frame, plus a small puff of dust.
- The white backgrounds are removed the same way as the other Flow art (Flow watermark, then cutout); the frames are cropped to one shared box so the bat does not shift between frames.
- `EnemyView` gets an optional frame-sequence player; other enemies are unchanged.

## 3. Tests

- **EditMode:**
  - A level-3 bat stops at p 0.40 for 0.45 s, then covers about 3× the ground in 0.5 s, brakes and flies normally.
  - A level-1 bat never dashes.
  - Control cancels the skill, and the skill is used only once.
  - Same seed, same result.
- **PlayMode:**
  - The view uses the flight frames, then wind-up, dash and brake in that order in a level-3 battle.
  - In level 1 the view shows only flight frames.
- **Evidence:** a frame strip of a level-3 bat doing its dash in `evidence/m39`. The economy report is run again. Opus review, then a gated merge.

## 4. Choices made by Claude (the user can change them)

- Trigger at p 0.40: a little past the middle of the field, so the player sees the wind-up before the bat closes in.
- The wind-up lasts 0.45 s: long enough to read as a warning and to react to.
- Dash ×3.0 for 0.5 s: the bat covers about one fifth of the field in one burst.
- The skill is used once per bat.
