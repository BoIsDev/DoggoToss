# M33 execution ledger — QUIT popup like pause, short status words (Windows review of m32-review, 2 points left)

Branch: `m33` (merged as `a0511ea`), follow-up `m33b` (merged as `293a1bb`). Both 2026-12-11. No separate spec or plan; the review points are in `m32-execution-ledger.md` (section "M33").

## Commits

| Commit | What |
|---|---|
| `b024b84` | M33: QUIT popup built like pause (buttons on the wooden bottom band); status words over the crowd, short-lived, capped, never stacked |
| `a0511ea` | Merge M33 |
| `14953ec` | M33b: word limits only for flavour words; IMMUNE and the King's shout always show (fixes 5 PlayMode failures pushed in M33) |
| `293a1bb` | Merge M33b |

## What changed (from `git show --stat`)

- `Presentation/Meta/QuitPopup.cs`: same 150 px bands as pause, STAY / QUIT on the bottom wood band, body is 2 bands plus the line.
- `Presentation/FloatingTextPool.cs`, `BattleView.cs`: status words (DODGE, SQUEAK!, SLIP!, TIED!, weapon words) spawn over the head, lift 46 px, live 0.42 s (was 0.7), at most 3 at once, skipped rather than stacked (`WordFloor` set by BattleView).
- M33b: only flavour words follow those rules (`Spawn(..., flavor: true)`); IMMUNE and the King's shout show as before.
- Tests: `ReviewFixTests` (Quit_ButtonsOnTheWoodBand_BodyHugsThem, Words_AboveTheBodies_FewAndShort, IMMUNE x4 all shown), `ReviewGallery` retargeted to `m33-review`.

## Process note

The M33 merge went out with 5 PlayMode failures: a command chain merged without checking the suite result (recorded in the M32 ledger as the author's mistake). M33b fixed them: the cap, floor and skip rules had also dropped messages the player needs and broke two older label tests.

## Self-review rounds (recorded)

DODGE over a monkey (spawn point), DODGE on TIED! (stacked), SQUEAK!/SLIP! pushed back down by the free-spot search. All fixed and re-shot.

## Tests

- After M33b: EditMode 436/436, PlayMode 244/244 (as recorded in the M32 ledger).
- Run before M33b: not recorded (the failing PlayMode run is described only as "5 failures").
- External review: not recorded for M33.

## Evidence

- `m33-review/` : 23 gallery shots plus `playtest-log.txt`; re-shot after M33b. See `m33-review/23-quit-popup.png`.
