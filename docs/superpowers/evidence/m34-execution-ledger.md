# M34 execution ledger — one popup frame (review: QUIT buttons straddled the cream/wood line)

Branch: `m34`, merged as `0804101` on 2026-12-11. Later follow-up: `c7a7ebd` (2026-12-12). No separate spec or plan.

## Commits

| Commit | What |
|---|---|
| `124f43c` | M34: one popup frame; buttons on the bottom wood with equal margins; pill labels best-fit with padding; per-popup margin test; gallery recaptured to `evidence/m34-review` |
| `e411f7f` | Review fixes: stretched wood band, frame sprite pinned by test, one-line pill labels |
| `0804101` | Merge M34 |
| `c7a7ebd` | fix(ui): PLAY and BATTLE keep their big word (M34's best fit capped every pill label at 38) |

## What changed

- Cause: `body.png`'s bottom band has about 112/176 px of plain wood; at edge 150 a 100-unit button row cannot fit with margins.
- `tools/kit/flow/process_flow.py`: new `footer_body` makes `body-footer.png` (plain wood stretched +47 px), border (48, 223, 48, 176).
- `Presentation/Meta/PopupFrame.cs` (new): Top 150 / Bottom 190 units, ButtonH 96, 18-unit gaps, side inset 44. Used by `SettingsPanel`, `ResultPanel`, `QuitPopup`.
- Pill labels: best fit 24-38, 22-unit padding.
- `Editor/KitImporter.cs` updated for the new sprite.
- Test: `ReviewFixTests.Popups_ButtonsOnTheBottomWood_EvenMargins`.

## Review (Opus, per the M32 ledger)

- Critical: none.
- Important, fixed: a repeated wood row made a dark bar, so the band is stretched; the fallback sprite gave wrong bands, so it now logs an error and the test pins sprite and border.
- Minor, fixed: pill labels could wrap, so the test checks the line count.
- Ruling: the text-fit / line-count assertions were added after the label change, not watched failing first. Cost if wrong: a label regression slips past the test, but screenshots would still show it.

## Follow-up `c7a7ebd`

M34's best-fit cap shrank every pill label. `ResultPanel.PillFont` sets a pill's size and raises the cap with it; Home PLAY (72) and BATTLE (64) use it. Test: `BigPill_WordKeepsItsSize`. The commit says it was not run on Windows (Unity not installed there at the time). A later fix, `ae39e5a` (2026-12-12), is also about big pills.

## Tests

EditMode 436/436 (1 explicit skipped), PlayMode 244/244 (24 explicit), as recorded in the M32 ledger. `c7a7ebd`: not run.

## Evidence

- `m34-review/`: 23 gallery shots plus `playtest-log.txt`.
