# M36 execution ledger — the next wave's preview waits for the coins (user)

Spec: part of `docs/superpowers/specs/2026-12-11-step5-game-feel-design.md` (step 5).
Branch: `m36`, merged as `9848141` on 2026-12-11.

## Commits

| Commit | What |
|---|---|
| `50cee4f` | M36: next wave's preview opens after the wave's coins land |
| `9848141` | Merge M36 |

## What changed

- Before: the clear hold ended at 0.7 s and opened the Wave N preview while the wave's coins (up to about 1.2 s) were still flying.
- Now the preview waits until the coins have landed, plus 0.15 s (`PreviewGap`).
- `FinishClearHold()` (Home, Back, Settings, tests) still lands the coins and opens the preview at once; a natural end of the hold does not.
- Files: `Presentation/RunScreen.cs`, `Tests/PlayMode/Step5FeelTests.cs`, `Tests/PlayMode/Playtest/FeelStrip.cs`.

## Tests

- New test: `Step5FeelTests.NextWavePreview_WaitsForTheCoinsToLand`. It failed first; the first failure exposed a test bug (wave 1's preview was never closed), which was fixed.
- Suites: EditMode 440/440, PlayMode 253/253 (as recorded in the M32 ledger).
- Review: not recorded.

## Evidence

- `m35-feel/`: finale frames at 0, 0.3, 0.75, 1.1, 1.4 and 1.9 s (`08-finale-0ms.png` to `13-finale-1900ms.png`), re-shot by this commit; `m35-feel/playtest-log.txt`.
