# M32 ledger — the Windows review of evidence/m31-review (8 points, user: "Gửi sang Mac", then "tự review lại… hoàn thiện")
1 Info under the HUD: one cream card — WAVE n badge, the wave summary on its right (wave 1: "Buy toys, place them in the bag, then
  BATTLE!"), the "New: …" line under them (two lines). "Wave cleared!" leaves when the wave popup folds. Card starts under the DEV chips.
2 "No anti-air!" left the BATTLE label (it pushed the word to the top edge): a red-on-cream tag under the button, Prepare only.
3 Battle: logical x drawn at 4 % + 86 % of the width (a hittable enemy is whole on screen, the spawn is at the edge); crowds fan out a
  little in x; the King is clamped on screen; plain hit numbers capped at 8 live (crits always), merge window 0.5 s; labels already up
  when the boss banner comes are cleared. Splash rings scaled to the drawn width.
4 Collection: LEVEL SELECT-style plaque (no gears), one back button (the BACK pill), grid centred, board hugging the grid, the detail
  panel takes the rest; names above the cards' bottom rim.
5 Map: the Shiba's feet on the coin's top rim — the number shows. "Level 1 CONTINUE with level 2 starred" came from the seeded shot
  (a run of level 1 in progress); the logic is right.
6 Shop offers named (ShortName), the name band sized with its font.
7 Defeat: the header's baked "SO CLOSE!" removed (process_flow.blank_bone → header-defeat-blank); the bone says KEEP GOING! / NICE TRY! /
  GOOD EFFORT! / SO CLOSE! by the wave reached.
8 Home tagline back, measured onto the logo ribbon's band; QUIT popup body hugs its buttons.
Tests: ReviewFixTests 6, ShopTests (tag, gone in battle), LevelFlowTests (number clear), HomeTests (tagline on the ribbon),
FieldMapperTests, PrepareLayoutTests, PopupDesignTests updated. Opus review: no critical; fixed — a test made unreachable by a stray
`yield break`, the y-jitter drew enemies away from their hits (x only, smaller now), negative detail height on landscape windows;
minors fixed: splash ring scale, defeat-line fit + tests, blank card on wave 1. Self-review rounds caught: card over the DEV chips,
warning tag over the Supplies rim then left on in battle, the King cut at the edge, a squashed tag.
Final: minor (deferred): boss hit numbers use the unclamped x near the edge; a future ad band would cover the warning tag.
Scenes: docs/superpowers/evidence/m32-review/ (23 shots).

## M33 — Windows review of m32-review (2 left)
1 QUIT popup: built like pause — the body uses the same 150 px bands, STAY / QUIT sit on the bottom wooden band (off the cream's
  dashed rim), the body is 2 bands + the line (no empty wood). Test: Quit_ButtonsOnTheWoodBand_BodyHugsThem.
2 Status words (DODGE, SQUEAK!, SLIP!, TIED!…): DODGE was spawned at the enemy's feet — now over the head like the others; every word
  lifts 46 px, never sits below a floor over the front lane's heads (BattleView sets FloatingTextPool.WordFloor), lives 0.42 s
  instead of 0.7, at most 3 at once, and is skipped rather than stacked or pushed back onto the bodies.
  Test: Words_AboveTheBodies_FewAndShort (cap, floor, no stacking).
Self-review rounds: DODGE over a monkey (spawn point), DODGE on TIED! (stacked), SQUEAK!/SLIP! pushed back down by the free-spot
search — all fixed and re-shot. Scenes: docs/superpowers/evidence/m33-review/.
M33b: the M33 merge went out with 5 PlayMode failures (a command chain merged without checking the suite result — my mistake):
the word cap/floor/skip also dropped messages the player needs (IMMUNE, the King's shout) and broke two older label tests. Now only
flavour words (DODGE, SQUEAK!, SLIP!, TIED!, weapon words) follow those rules (Spawn(…, flavor: true)); everything else shows as before.
Test added: IMMUNE ×4 all shown. Suites: EditMode 436/436, PlayMode 244/244. Scenes re-shot in m33-review.

## M34 — one popup frame (review: QUIT buttons straddled the cream/wood line)

- Cause: body.png's bottom band has ~112/176 px of plain wood; at edge 150 a 100-unit button row cannot fit with margins.
- body-footer.png (process_flow.footer_body): the bottom band's plain wood stretched +47 px (LANCZOS) — border (48, 223, 48, 176).
- PopupFrame: Top 150 / Bottom 190 units, wood 16–148 above the body's bottom, ButtonH 96 → 18-unit gaps above and below, side inset 44.
  Used by SettingsPanel (home + pause), ResultPanel (Victory/Defeat), QuitPopup.
- Pill labels: best fit 24–38, 22-unit padding off the ends.
- Test: ReviewFixTests.Popups_ButtonsOnTheBottomWood_EvenMargins — the frame sprite, its border and its scale; every button on the wood with equal gaps, clear of the sides and its neighbour; label fits on one line.
- Opus review: no Critical. Important (fixed):
  - a repeated wood row made a dark bar, so the band is now stretched;
  - the fallback sprite gave wrong bands, so it now logs an error, and the test pins the sprite and border.
  Minor (fixed): pill labels could wrap, so the test now checks the line count.
- Ruling: the text-fit / line-count assertions were added after the label change, not watched failing first. Cost if wrong: a label regression slips past the test, but the screenshots would still show it.
- Tests: EditMode 436/436 (1 explicit skipped), PlayMode 244/244 (24 explicit). Evidence: evidence/m34-review (23 shots).

## M35 — step 5, game feel (spec: specs/2026-12-11-step5-game-feel-design.md)

- **Audit:** the battle feel already existed (sparks, hit-stop, combo pitch, boss moments). Five gaps were filled:
  - PressFeel on every factory button.
  - PopIn on Settings/pause and Quit.
  - ScreenFade on Home, Levels and Collection.
  - The Victory reveal: stars in turn with a rising chime, and numbers counting up.
  - Haptics wired to the Vibration toggle: light on crit, medium on leak, heavy on boss kill, the wave's last kill and victory.
- **Battle rhythm (found while testing):** the field was hidden in the same tick as the wave's last kill (`Battle.End` in OnPhaseChanged), so neither the finale nor "Wave cleared!" was ever seen over the field.
  - Now the RunScreen clear hold keeps the field up 0.7 s, then the dock slides in. The beat shows the finale burst, "Wave cleared!" and the coins flying to the wallet.
  - `FinishClearHold()` jumps to the end. Reduce Motion: no hold.
- **Ruling:** three older tests stepped to Prepare and checked the shop at once. They now call FinishClearHold(): the beat is intended behaviour. Cost if wrong: none, because the hold is tested on its own.
- **Opus review:** no Critical. Important, all fixed with tests watched failing first:
  - Android vibrate permission and JNI cost: the vibrator is cached and Handheld.Vibrate is referenced.
  - A press during a tween left the button shrunk: tweens complete on press (Press_DuringAScaleTween_EndsAtFullSize).
  - The hold ran on behind Home: Home, Back and Settings now end the beat (ClearHold_HomeDuringTheBeat_...).
  - A battle started during the hold was set up twice: any other phase change ends the beat (ClearHold_BattleStartedDuringTheBeat_...).
  - Minors fixed:
    - non-numeric reward text is kept as is;
    - ShowBag finishes the reveal;
    - Haptics.Reset clears the last kind.
- **Deferred minors:**
  - PopIn's rest scale is stale if the screen is resized during the 0.26 s open.
  - With the star art missing, the reveal shows no stars.
- **Tests:** EditMode 440/440, PlayMode 252/252. Evidence:
  - evidence/m35-feel holds 17 frames over time: press, popup, finale and beat, victory.
  - evidence/m35-review holds the 23 shots.

## M36 — the next wave's preview waits for the coins (user)

- Before: the hold ended at 0.7 s and opened the Wave N preview while the wave's coins (up to about 1.2 s) were still flying.
- Now the preview waits until the coins have landed, plus 0.15 s (`PreviewGap`).
- `FinishClearHold()` (Home, Back, Settings, tests) still lands the coins and opens the preview at once. A natural end of the hold does not.
- Test: Step5FeelTests.NextWavePreview_WaitsForTheCoinsToLand. It failed first; the first failure exposed a test bug (wave 1's preview was never closed), which is fixed.
- Evidence: the m35-feel finale frames at 0, 0.3, 0.75, 1.1, 1.4 and 1.9 s.
- Suites: EditMode 440/440, PlayMode 253/253.
