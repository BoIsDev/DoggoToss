# M39 execution ledger — the bat: Flow frame-by-frame flight + dash skill from level 3 (user)

Spec: `docs/superpowers/specs/2026-12-11-m39-bat-dash-design.md`
Branch: `m39`, merged as `e2bdcbe` on 2026-12-11.

## Commits

| Commit | What |
|---|---|
| `11b3457` | M39: bat frame-by-frame flight + dash skill from level 3 (Flow art), flyers drawn over the crowd |
| `acbd2ef` | Review fixes: no GC on spawn, hits land on a flyer's body, one sort key, body share from the script |
| `21d7371` | M39 evidence + ledger |
| `e2bdcbe` | Merge M39 |

## What changed

- Art: 11 Flow frames (single, fly 1-6, windup, dash 1-2, brake), downloaded as one atlas because Chrome blocked multiple downloads. `tools/kit/flow/process_bat.py` removes the sparkle, cuts the white, crops every frame with one shared box; body share goes to `raw/bat/bat-frames.json` and the `KitArt.BatBody` constants.
- Sim: `EnemySkill.DashOnce` (1024), `CombatDef`, `GdV1`, `Combat.asset`, `CombatSim(.Status).cs`, `EnemyState`; `Levels.Build` gives the bat the skill in level 3+. Phases: wind-up at p 0.40 (still 0.45 s), dash x3 for 0.5 s, brake x0.3 for 0.25 s; used once; stun and root cancel it.
- View: `EnemyView`, `BattleView`, `KitArt`: 6-frame loop at 12 fps per bat out of step, red "!" with quiver on wind-up, dash frames every 0.08 s with whoosh, brake puff; flyers drawn above the ground crowd and lifted 0.07 of the field.
- Found by the author: DashOnce first took Armored's bit (512), so every turtle dashed; `SkillFlags_AreDistinct_TurtlesNeverDash` went red, then green.
- Tests: `EditMode/Combat/BatDashTests`, `PlayMode/BatViewTests`, capture `Playtest/BatStrip`.

## Review (Opus)

- Critical, fixed: a per-spawn array allocation (player GC gate passed).
- Important, fixed: hits drew below a flying bat (EventSpot; `HitsOnAFlyer_LandOnItsBody` red then green).
- Important (spec): a slow does not cancel the dash, like the boar; spec updated.
- Minor: FeetOf and the sort share one key; doc comment moved; script writes the JSON and the brake puff is left out of the body share.

## Economy after the dash

L1 78%, L2 62%, L3 60%, L4 51%, L5 43%, all inside their bands (`m37-economy-report.md`).

## Tests

- EditMode 456/456, PlayMode 263/263 (full run, because shared code changed).
- Pre-existing, not from M39: in the player run (StandaloneOSX), `ShopPrices_StayOnOneLine_NamesClearTheIcon` and `Labels_InACrowd_StayBelowTheHud_AndApart` fail on main too (player resolution only); deferred.
- Process note from the user: from now on run only the tests for what changed.

## Evidence

- `m39/`: 14 frames (idle p0.62-0.69, wind-up p0.70, dash p0.73-0.95, hit), `strip-dash-into-doggo.png`, `playtest-log.txt`.
- Ledger text also in `m32-execution-ledger.md` section "M39".
