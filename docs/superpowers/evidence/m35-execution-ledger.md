# M35 execution ledger — step 5, game feel

Spec: `docs/superpowers/specs/2026-12-11-step5-game-feel-design.md`
Branch: `m35`, merged as `0327f1c` on 2026-12-11.

## Commits

| Commit | What |
|---|---|
| `e129193` | M35 (step 5): press, popups, screen fades, victory reveal, wave finale + beat, haptics |
| `01620f3` | Review fixes: hold ends on Home/Back/Settings/new phase, press completes tweens, Android vibrator cached + permission |
| `0327f1c` | Merge M35 |

## What changed

New `Presentation/Feel/`: `PressFeel`, `PopIn`, `ScreenFade`, `RewardReveal`, `Haptics`. Wired into `UiFactory` buttons, Settings/Quit popups, Home/Levels/Collection fades, `ResultPanel` (victory reveal, stars with rising chime, counting numbers), `RunScreen` (wave finale + clear hold), `BattleView`, `Bootstrap`.
Tests: `Presentation/FeelCurveTests` (EditMode), `Step5FeelTests` (PlayMode), `FeelStrip` capture.

- Audit: battle feel already existed; five gaps filled (press, popups, fades, victory reveal, haptics tied to the Vibration toggle).
- Battle rhythm found while testing: the field was hidden in the same tick as the wave's last kill, so the finale and "Wave cleared!" were never seen. Now `RunScreen` holds the field 0.7 s, then the dock slides in; `FinishClearHold()` jumps to the end; Reduce Motion has no hold.
- Ruling: three older tests now call `FinishClearHold()` because the beat is intended. Cost if wrong: none, the hold is tested on its own.

## Review (Opus)

- Critical: none.
- Important, fixed with tests watched failing first: Android vibrate permission and JNI cost (vibrator cached); a press during a tween left the button shrunk; the hold ran on behind Home; a battle started during the hold was set up twice.
- Minor, fixed: non-numeric reward text kept; `ShowBag` finishes the reveal; `Haptics.Reset` clears the last kind.
- Deferred minors: PopIn rest scale stale if resized during the 0.26 s open; with star art missing the reveal shows no stars.

## Tests

EditMode 440/440, PlayMode 252/252 (as recorded in the M32 ledger).

## Evidence

- `m35-feel/`: 17 frames over time (press, popup, finale, victory) plus `playtest-log.txt`.
- `m35-review/`: 23 gallery shots plus `playtest-log.txt`.
