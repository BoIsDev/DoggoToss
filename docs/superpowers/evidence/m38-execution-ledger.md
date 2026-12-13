# M38 execution ledger — the Shiba hops onto the tapped level (user)

Branch: `m38`, merged as `072b25e` on 2026-12-11. No separate spec or plan.

## Commits

| Commit | What |
|---|---|
| `f236e65` | M38: the Shiba hops onto the tapped level on the map |
| `072b25e` | Merge M38 |

## What changed

- `Presentation/Meta/LevelMapPanel.cs` (+87 lines): the Shiba sits on the selected level. Tapping another open level makes it hop over in 0.42 s (InOutSine path with an arc), then a 0.14 s landing squash keeps its feet on the coin and plays a paw sound.
- A locked level keeps it where it is. Reduce Motion moves it at once. Opening the map seats it on the current level without a hop. The seat rule is unchanged (never covers another coin's number or stars).
- Ruling: the halo stays on the level the player is on (progress) while the Shiba follows the selection. Cost if wrong: one line to move the halo too.
- Test: `LevelFlowTests.TapALevel_TheShibaHopsOntoIt`. It failed first (members did not compile), then the jump-height threshold used wrong units and was made relative. Capture helper: `Playtest/HopStrip.cs`.

## Tests

PlayMode 260/260 (as recorded in the M32 ledger). EditMode: not recorded for this milestone. Review: not recorded.

## Evidence

- `m38-hop/`: 7 frames (on level 1, hop at 100/210/320/460/800 ms, on level 2) plus `playtest-log.txt`.
