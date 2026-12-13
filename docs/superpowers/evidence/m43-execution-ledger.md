# M43 execution ledger — Home shows the level with its name, no tagline (user)

Branch: `m43`, merged as `df44eeb` on 2026-12-12. No separate spec or plan.
Note: there is no commit named M42; a `m42-review/` gallery exists; it was added by commit `ae39e5a` (big pills PLAY/BATTLE fix, 2026-12-12). `docs/HANDOFF-2026-12-13.md` also says no commit is named M42.

## Commits

| Commit | What |
|---|---|
| `2d3869c` | M43 (user): Home shows the level with its name on a flat cream tag; the logo's tagline and ribbon are gone |
| `df44eeb` | Merge M43 |

## What changed

- `Presentation/Meta/HomeScreen.cs` (40 lines): level label reads "LEVEL n · NAME" (with "· WAVE n" when a run is in progress) on a flat `cream-pill` tag; the tagline under the logo is removed.
- `tools/kit/flow/logo_no_ribbon.py` (new) and `Resources/Kit/Popup/home-logo.png`: the logo with its ribbon removed.
- `Tests/PlayMode/HomeTests.cs`: label tests now expect "LEVEL 1 · BACKYARD", "LEVEL 1 · BACKYARD · WAVE 2", "LEVEL 2 · NIGHT FLYERS"; `Playtest_NoTagline_LevelTagWithName_ClearOfPlay_ShibaWhole` checks no `Logo/Tagline`, the logo at its own aspect, the tag sprite, one line, words fit and clear of the tag's ends.
- `Playtest/ReviewGallery.cs` retargeted to `m43-review`.

## Tests

Counts not recorded for M43 itself. Latest recorded: EditMode 456/456, PlayMode 264/264, player GC gate 4/4 on Windows at `8fb27d3` (2026-12-13). Review: not recorded.

## Evidence

- `m43-review/`: 23 gallery shots, `home-quit.png`, `playtest-log.txt`.
