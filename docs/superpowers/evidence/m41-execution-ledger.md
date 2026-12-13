# M41 execution ledger — the bat dashes all the way into Doggo, smoother frames (user)

Branch: `m41`, merged as `f0c1d10` on 2026-12-11. No separate spec or plan; builds on `docs/superpowers/specs/2026-12-11-m39-bat-dash-design.md`.

## Commits

| Commit | What |
|---|---|
| `9e4dc5e` | M41 (user): the bat dashes all the way into Doggo; 12 flight + 3 wind-up + launch + 3 dash frames from Flow; L4/L5 retuned |
| `f0c1d10` | Merge M41 |

## What changed (108 files, mostly art)

- Sim: `Core/Combat/CombatSim.cs`, `Core/Data/GdV1.cs`, `Data/v1/Combat.asset` so the dash reaches Doggo.
- Art: new Flow frames (12 flight, 3 wind-up, launch, 3 dash) through `tools/kit/flow/process_bat.py`; `KitArt.cs` constants updated.
- `Core/Levels/Levels.cs`: L4/L5 retuned; `LevelsTests` updated.
- Tests: `BatDashTests`, `PlayMode/BatViewTests`, `Playtest/BatStrip` updated; new `EditMode/Balance/BatDashSweep.cs`.
- Economy report `m37-economy-report.md` regenerated: L4 HP scale 1.00 -> 43% (w5:54), L5 0.69 -> 41% (w5:56); both inside their bands, starter bag 0 wins.

## Tests

Counts not recorded for M41 specifically. The next recorded full counts are EditMode 456/456 and PlayMode 264/264 at `8fb27d3` (2026-12-13, Windows, per the `docs/DoggoToss_BuildPrompt.md` log). Review: not recorded.

## Evidence

- `m39/` re-shot by this commit (including `playtest-log.txt` and `strip-dash-into-doggo.png`).
- `m37-economy-report.md`.
