# Step 6 — Economy + rewarded ads (M37) · Design

- **Date:** 2026-12-11 · **Process step:** 6 (tutorial / economy / monetization), 5 levels.
- **User:** "làm đi" for rewarded ads only (option 1). "k cần tutorial": the tutorial is out of scope; the existing 3-hint tutorial stays as it is.
- **Status:** waiting for the user's approval.

## 1. Purpose

- The 5 levels have a coin economy that feels fair and rises step by step. That needs measured numbers, not guesses.
- Monetization uses only rewarded ads that the player chooses to watch, built against a fake ad service. The real SDK (AdMob / LevelPlay) needs the user's account and comes at release (step 11).

## 2. Goals / Non-goals / Anti-goals

**Goals**
- E1. One balance report for all 5 levels: 30 seeds × 2 bots (starter bag only; reasonable buyer). It records win rate, the wave where runs are lost, and coins left unspent per wave. It is written to `evidence/m37-economy-report.md`.
- E2. Targets (asserted by the test). If a level misses one, the level's numbers change (wave rewards, start coins, reroll), not the bot.

  | Level | Starter-only wins | Buyer win rate |
  |---|---|---|
  | 1 | 0 (clears wave 1) | 70–95% |
  | 2 | 0 | 55–85% |
  | 3 | 0 | 45–75% |
  | 4 | 0 | 35–65% |
  | 5 | 0 | 25–55% |

  The win rate must not rise from one level to the next. A buyer never ends a wave with more than 40 unspent coins (wasted money means the shop has nothing worth buying).
- A1. **Revive (rewarded):** after a defeat, the result shows "WATCH AD · REVIVE" once per run. After the ad, the same wave is fought again from its Prepare, with HP at 50% of max, the bag as it was, and that wave's shop. No second revive in the same run. The revive survives a save and restore.
- A2. **Free reroll (rewarded):** in the shop, while the player cannot pay for a reroll, an "AD" reroll button offers one free reroll per wave.
- A3. **`IAdService`** (`ShowRewarded(placement, Action<bool> done)`, `IsReady`):
  - `FakeAdService` shows a 2 s "AD" overlay with a close button and rewards on completion. A close before 2 s gives no reward.
  - It is swapped for the real SDK later. Settings / DEV can force "no fill" to test failures.
  - When no ad is ready, the buttons are hidden, never dead.

**Non-goals:** the tutorial, IAP, interstitials, a real SDK, analytics, a persistent meta currency.

**Anti-goals:**
- An ad the player did not ask for.
- A reward lost after a watched ad (the result is applied before the overlay closes).
- A revive that can be farmed: once per run, saved.
- Ad buttons in the way of the normal flow: they are secondary; TRY AGAIN and REROLL stay primary.

## 3. Approaches

- **A (chosen): an ad service interface plus a fake.** The game logic (revive and free reroll in Core, testable) does not know about ads. Presentation asks the service, then calls `RunFlow.Revive()` / `Shop.FreeReroll()`. Testable headless; the real SDK is one new class.
- B — wire the SDK now: needs the user's account and a native build; not testable here.
- C — ads only as UI mock-ups without rules: no tests, and the rules would have to be redone later.

## 4. Design

- **Core**
  - `RunFlow.CanRevive`: Defeat and not yet revived.
  - `RunFlow.Revive()`: HP = max(1, MaxHp/2); Phase = Prepare at the same wave; the bag and the shop stay as they were when the battle started (a battle changes neither); Kills/Leaks go back to their values at that start; `Revived = true`. A defeat that can still be revived is saved as that Defeat (`|D`), so closing the app — or the OS killing it during the ad — keeps the offer (review M37).
  - `RunSnapshot` saves `Revived` (v3; v1 and v2 still load).
  - `ShopService.CanFreeReroll`: not used this wave and coins < reroll cost.
  - `ShopService.FreeReroll()`: does not change the cost ladder.
- **Presentation**
  - `Ads/IAdService` and `Ads/FakeAdService`, built in Bootstrap.
  - `ResultPanel`: a secondary "▶ REVIVE" pill on Defeat when `CanRevive && IsReady`.
  - `ShopView`: an ▶ badge on REROLL when `CanFreeReroll && IsReady`.
  - `AdOverlay`: a dim, an "AD" card, a 2 s progress bar and a close (X).
- **Economy**
  - `Levels.Build(level)` gets per-level economy knobs: start coins and wave rewards.
  - A new `EconomyReportTests` covers levels 1–5. The values are tuned until E2 passes.

## 5. Tests

- EditMode:
  - revive: rules, once per run, the saved flag, the HP value, the same shop;
  - free reroll: only when broke, once per wave, cost ladder unchanged;
  - the economy report with E2 targets.
- PlayMode:
  - defeat, then REVIVE, then the ad overlay, then Prepare at the same wave;
  - closing the ad early gives no revive;
  - no fill hides the button;
  - the reroll ad badge appears only when broke.
- Evidence: shots of the defeat with REVIVE, the ad overlay, and the shop with the ad reroll, in `evidence/m37`. The 23-shot review is recaptured. Opus review. Gated merge.

## 6. Done when

- E2 holds for all 5 levels.
- Revive and free reroll work with the fake ad, including the failure paths.
- All suites are green and the opus review has no open Critical or Important.
