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

## M37 — step 6: economy + rewarded ads (spec: specs/2026-12-11-step6-economy-ads-design.md; tutorial dropped by the user)

**Economy, measured.** EconomySweep and EconomyReportTests ran 96 seeds per level with 2 bots.
- Coins are not wasted: at most 21 unspent going into a battle (limit 40). Prices and rewards are kept as they were.
- Difficulty was retuned through HpScales {0.86, 0.78, 0.96, 1.03, 0.89}.
  - Before: L1 about 40%, with cliffs at L2 and L5.
  - Now the buyer wins L1 78%, L2 62%, L3 60%, L4 52%, L5 47%.
  - The starter bag alone never wins.
  - Report: evidence/m37-economy-report.md.

**Rulings**
- The user said "tự test và đánh giá để tự cân bằng", so the bands are my call: L1 70–92%, then lower each level, down to L5 30–52%.
  - Cost if wrong: a re-tune of five numbers.
- LevelsTests now allows L1 ≠ 1.0 and a scale of at least 0.75, because the new curve is intentional.
- RunSaveTests: a defeat that can still be revived keeps a `|D` save and comes back as that Defeat; a defeat after the revive was used clears the save.
- The two save tests now expect v3.

**Rewarded ads (fake service, real SDK at release)**
- Revive: once per run, from the Defeat popup's "WATCH AD · REVIVE". It replays the same wave at half HP with the bag and shop as they were.
- Free reroll: once per wave, only when the player cannot pay; the REROLL price chip reads "AD".
- Closing the ad early gives nothing; no fill hides the buttons; Back closes the ad.

**Opus review.** No Critical. Important, fixed with tests watched failing first:
- The revive offer was lost if the app closed or died during the ad. Fixed with RunSnapshot.MarkDefeat and Bootstrap keeping `|D`. Tests: DefeatMark_ComesBackAsTheDefeat_WithTheReviveOffer and Relaunch_OnTheDefeat_KeepsTheReviveOffer.
- Kills and leaks counted twice after a revive. Fixed by restoring them to the battle-start values (Revive_PutsBackTheKillsAndLeaksOfTheLostBattle).

**Ruling (Important 3):** nearly all losses fall at wave 5 (the boss), so waves 1–4 put little pressure on the player. This is pacing inside a level, which is step 8 (difficulty balancing). It is left for step 8 and noted here. Cost if wrong: early waves stay easy until step 8.

**Minor fixed:**
- The ad overlay stays the last sibling, so nothing opens over the ad.
- AdService treats a destroyed service as none.
- The spec now says the shop is kept, not reopened, on revive.

**Deferred minor:**
- RerollAd only refreshes on shop or inventory changes, which matters once a real SDK can become ready late.
- FreeReroll has no phase check.
- The revive pill is not covered by the frame test.
- The economy test is slow (960 runs) and rewrites its report on every run.

**Tests:** EditMode 448/448, PlayMode 259/259.

**Evidence:** evidence/m37 (5 shots: broke shop with the AD reroll, the ad playing, after the free reroll, defeat with revive, revived at half HP) and evidence/m37-review (23 shots).

## M38 — the Shiba hops onto the tapped level (user)

- On the level map, the Shiba now sits on the *selected* level. When the player taps another open level, it hops over in 0.42 s: an InOutSine path with an arc, then a 0.14 s landing squash that keeps its feet on the coin and plays a paw sound.
- A locked level keeps it where it is. Reduce Motion moves it there at once. Opening the map seats it on the current level without a hop.
- The seat rule is unchanged: it never covers another coin's number or stars.
- Ruling: the halo stays on the level the player is actually on (progress), while the Shiba follows the selection. Cost if wrong: one line to move the halo too.
- Test: LevelFlowTests.TapALevel_TheShibaHopsOntoIt. It failed first: the members did not compile; then the jump-height threshold used the wrong units and was made relative.
- Evidence: evidence/m38-hop (7 frames).
- PlayMode 260/260.

## M39 — the bat: Flow frame-by-frame flight + dash skill from level 3 (user)

- **Art.** 11 Flow frames: single, fly 1–6, windup, dash 1–2, brake. They are downloaded as one atlas, because Chrome blocked multiple downloads until the user allowed them.
  - tools/kit/flow/process_bat.py removes the sparkle, cuts the white away, drops specks, and crops every frame with one shared box.
  - The body share goes to raw/bat/bat-frames.json and into the KitArt.BatBody constants.
- **Sim.** EnemySkill.DashOnce (1024); Levels.Build gives the bat this skill in level 3+. The phases:
  - wind-up at p 0.40: holds still for 0.45 s;
  - dash: ×3 for 0.5 s;
  - brake: ×0.3 for 0.25 s;
  - then it flies on. The dash is used once; stun and root cancel it.
- **View.**
  - 6-frame loop at 12 fps, each bat out of step with the others.
  - Wind-up frame with a red "!" and a quiver.
  - Dash frames alternate every 0.08 s with a whoosh; the brake frame comes with a puff.
  - Flyers are drawn above the ground crowd and lifted 0.07 of the field (before, a bat behind a turtle could not be seen).
- **Found myself:** DashOnce first took Armored's bit (512), so every turtle dashed. Test SkillFlags_AreDistinct_TurtlesNeverDash went RED, then GREEN after the fix.
- **Opus review:**
  - Critical: a per-spawn array allocation. Fixed (no array; the dictionary is pre-sized). The player GC gate passed.
  - Important: hits drew below a flying bat. Fixed with EventSpot; test HitsOnAFlyer_LandOnItsBody went RED, then GREEN.
  - Important (spec): a slow does not cancel the dash, like the boar. The spec was updated.
  - Minor: FeetOf and the sort now share one key; a doc comment was moved back; the script writes the JSON and the brake puff is left out of the body share.
- **Economy after the dash** (EconomyReportTests): L1 78%, L2 62%, L3 60%, L4 51%, L5 43%, all inside their bands.
- **Tests:** EditMode 456/456, PlayMode 263/263 (full run, because shared code changed).
- **Pre-existing failures, not from M39:** in the player run (StandaloneOSX), ShopPrices_StayOnOneLine_NamesClearTheIcon and Labels_InACrowd_StayBelowTheHud_AndApart fail on main too. They only show at the player resolution and are deferred.
- **Process note (user):** from now on, run only the tests for what changed.
