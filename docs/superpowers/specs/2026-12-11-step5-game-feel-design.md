# Step 5 — Game feel (M35) · Design + plan

- **Date:** 2026-12-11 · **Process step:** 5 (animation / VFX / SFX / game feel), 5 levels.
- **Request:** "tập trung vào gameplay và feeling" — music and splash later. All choices are **[Claude]** (autonomous by agreement).

## 1. What exists (audit)

Battle feel is already rich (M4a/M7/M12):
- Throws: a sound per toy, spinning projectiles with trails, and the bag piece kicks.
- Hits: sparks, debris, squash and knockback, a white flash, numbers, crit screen flash and hit-stop.
- Kills: a pop, a burst and a sparkle, with a rising combo pitch.
- Boss: a banner, a darkened field and a stomp shake; on its death a slow-mo fall.
- Leak: shake, a red vignette and a HUD hurt.
- Wave flow: a wave banner, "Wave cleared!" and coins flying to the HUD.
- Victory: confetti and the popup springs in.

## 2. Gaps → goals

| # | Gap | Goal |
|---|-----|------|
| G1 | No button gives press feedback | Every button dips on press (0.92) and springs back (OutBack), with a soft tap. |
| G2 | Victory: 3 stars appear at once and the numbers are static | Empty slots first, then each earned star pops in turn with a rising chime. Reward numbers count up. |
| G3 | Popups and screens snap in | Popups (Settings / pause, Quit) fade their dim in and spring the panel in. Map, Collection and Home fade in. |
| G4 | The last kill of a wave looks like any kill | A finale on the wave-clearing kill: bigger burst, short shake, flash and a heavy haptic. |
| G5 | The Vibration toggle does nothing | `Haptics` pulses on crit (light), leak (medium), boss/finale kill and victory (heavy), gated by the setting and throttled. |

**Non-goals:** music, splash, new art, new sfx assets (reuse SfxSynth).

**Anti-goals:**
- feel that slows input (no tap waits on an animation; animations never block clicks);
- anything that ignores Reduce Motion (G1–G4 motion off, G5 still on: it is not motion);
- a reveal that hides the result from tests or screenshots (a `Finish` path).

## 3. Approaches

- **A (chosen) — small self-updating components** (unscaled time, pure easing helpers): `PressFeel`, `PopIn`, `ScreenFade`, and a reveal clock in `ResultPanel`. They work on meta screens that have no `Tweener`, they are testable through pure functions, and each owns one job.
- B — route everything through `Tweener`: the meta screens have none, and the press scale would fight popup scale tweens.
- C — the Unity Animator: assets for every screen, and hard to test.

## 4. Design

- `Feel/PressFeel` (MonoBehaviour, IPointerDown/Up/Exit):
  - `static float ScaleAt(bool held, float t)`: held eases 1→0.92 over 0.06 s; released runs 0.92→1 over 0.2 s with OutBack.
  - It multiplies the base scale captured on press and restores it exactly at the end.
  - It plays `Sfx.Pick` at pitch 1.15 on down. Reduce Motion: no scale, sound kept.
  - It is added in `UiFactory.Button`.
- `Feel/PopIn` (MonoBehaviour):
  - `static void Play(RectTransform panel, Graphic dim, float dimAlpha)`.
  - Panel scale `rest*(0.85→1)` OutBack over 0.26 s; dim alpha 0→dimAlpha over 0.15 s.
  - `Finish()` snaps to the end. Reduce Motion: instant.
  - Used by SettingsPanel.Show and QuitPopup.Show.
- `Feel/ScreenFade`: `static void In(GameObject screen, float seconds = 0.2f)` through a CanvasGroup alpha 0→1. Used by LevelMapPanel.Show, CollectionScreen.Show and HomeScreen.Show. Reduce Motion: instant.
- `Feel/RewardReveal` (pure):
  - `StarScale(int i, float t)`: 0 before `0.3 + 0.28 i`, then OutBack over 0.3 s up to 1.
  - `CountUp(int target, float t)`: from 0 at 0.25 s to the target at 0.95 s (OutCubic).
  - `Done(float t, int stars)`.
  - ResultPanel drives it from Update with its own age (unscaled):
    - a star chime is `Sfx.Coin` at pitch 1 + 0.15 i when star i starts;
    - the unlock footer pulses once at the end;
    - `FinishReveal()`; Reduce Motion means it is finished at once.
  - `RewardTexts` keep their final values; the shown text animates.
- `Feel/Haptics` (static):
  - Kinds `Light | Medium | Heavy`; `Enabled` is set by Bootstrap.ApplySettings from `Settings.Vibration`.
  - `bool Gate(kind, now)`: Light ≥ 0.15 s apart, any kind ≥ 0.06 s apart.
  - `Count` / `Last` for tests.
  - Android uses the Vibrator for 12 / 25 / 50 ms. iOS sends only Heavy, through `Handheld.Vibrate`. The Editor only counts.
- Finale (G4): in `BattleView.Consume`, after the events, a Kill this tick with `sim.Outcome == WaveCleared` (non-boss) gives:
  - a burst of 22 and sparkle 5;
  - `Shake(0.22)`, `FlashScreen(0.1)`;
  - `Haptics.Pulse(Heavy)`;
  - `LastFinaleTick` for tests.

## 5. Tasks (TDD; EditMode for pure helpers, PlayMode for wiring)

1. PressFeel + UiFactory.Button: `PressFeelTests` (ScaleAt curve; pointer down/up restores the base scale; Reduce Motion keeps scale 1).
2. PopIn + ScreenFade, wired into Settings / Quit / Map / Collection / Home: `PopInTests` (mid-animation the panel is smaller and the dim lighter; Finish gives rest scale and target alpha; Reduce Motion is instant; a click during the animation still works).
3. RewardReveal + ResultPanel: `RewardRevealTests` (curve values, staggered stars, count-up end values) and a PlayMode check that the stars pop in order and FinishReveal shows the final values. Galleries call FinishReveal or wait.
4. Haptics + wiring (crit, leak, boss kill, finale, victory): `HapticsTests` (gate, throttle, disabled when the setting is off).
5. Wave finale in BattleView: a PlayMode test that clears wave 1 and checks the finale fired once and on the clearing tick.
6. Evidence: a feel strip (frames over time of a press, a popup open, the victory reveal and a finale) to `evidence/m35-feel`; recapture the 23 review shots to `evidence/m35-review`; opus review; ledger; gated merge; Mac build; report.

## 6. Done when

All suites are green, the frames show each effect, and Reduce Motion turns every motion off. The opus review has no open Critical or Important.
