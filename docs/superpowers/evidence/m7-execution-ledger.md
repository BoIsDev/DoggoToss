# M7 ledger — plan: docs/superpowers/plans/2026-12-09-m7-game-feel.md
Groups A, B, C1/C2/C4/C5, D1 were written on Windows (Unity 6000.0.69f1) and re-verified on Mac (6000.0.71f1): EditMode 406/406, PlayMode 136/136, player GC 3/3, bots 2/2.
Rest (Mac, branch m7/rest): C3, D3, E1–E5; Mac playtest fixes: confetti under the HUD, labels kept apart and out of the HUD.
Ruling: the rest tests were written before the code, but the first run failed to compile, so individual RED was not observed except the crowd-label and slow-mo tests — cost if wrong: a test that would pass vacuously.
Ruling: the GC gate runs two bags (four 2×2-heavy bags can't hold all toys in 4×4) — cost: a toy combination not measured together.
Final: review opus — 0 Critical, 2 Important, 10 Minor.
Final: fixed A4 boss-kill slow-mo missing — BossKill_SlowsTheBattle_Briefly RED→GREEN, PlayMode 148/148.
Final: fixed GC gate blind spots (chicken/rope/banana words, traps, summon "!" at 64, glyph prewarm) — gate 4/4 on player (not observed red first).
Final: minor (deferred): drums keep playing under the Defeat result while the King is alive.
Final: minor (deferred): drum sync sets timeSamples before Play (unverified on device).
Final: minor (deferred): reroll then buy within 0.3 s leaves a card shifted until the next layout.
Final: minor (deferred): Battle started mid-reroll leaves cards edge-on until Prepare returns.
Final: minor (deferred): downward label search has no bottom clamp; sideways candidates re-clamped at edges; labels rise 50 px into the DEV row late in life.
Final: minor (deferred): crit stars, kill sparkles and the banner briefly cover enemy HP bars.
Final: minor (deferred): enemy view pool can grow when 64 enemies + a split/summon on a kill frame.
Final: minor (deferred): heartbeat keeps beating under the pause modal / Settings.
Final: minor (deferred): at 2×/4× dev speed a kick during the dock slide can leave a piece off-grid.
Final: minor (deferred): _flyCard never cleared (a later stash add with the SOLD card detail open flies from the card).

## M7b — minors 1–6 (branch m7b/minors)
Final: fixed drums under Defeat — Defeat_WithKingAlive_StopsTheDrums RED→GREEN.
Final: fixed reroll+buy card offset — RerollThenBuy_LeavesCardsInPlace RED→GREEN (test retimed to 0.25 s to reproduce).
Final: Ruling: battle mid-flip already fixed by the dock relayout (ShopView.Layout ends the flip); BattleMidFlip_CardsComeBackFlat passes, OnDisable also ends it now.
Final: fixed labels leaving the field / rising into the DEV row — Labels_StayInsideTheField_ForTheirWholeRise RED→GREEN.
Final: fixed effects over enemy HP bars — bars and badges on an Overheads layer above stars/sparkles/banner, under numbers — EnemyHpBars_DrawOverEffects_UnderNumbers RED→GREEN.
Final: fixed heartbeat under Pause/Settings — Heartbeat_RestsWhilePaused RED→GREEN.
Suites: PlayMode all green (M7 suites 52/52 after the last fix; full run 153 + 1 fixed), player GC 4/4, bots 2/2.
Still deferred: 7 drum sync on device (M5b), 8 enemy pool growth at the 64 cap, 9 kick at dev speed, 10 stale _flyCard.
