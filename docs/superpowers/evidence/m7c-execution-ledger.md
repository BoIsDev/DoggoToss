# M7c ledger — prepare UI from the user's demo request (2026-12-09)
Process step (user's 11-step table): step 2/4 work (UI style + screens) — requested directly by the user.
Request: tap a shop card buys at once; info only on hover (long press on touch); bag power row (damage, speed, crit + icons) above the backpack; UI lifted so a banner ad fits at the bottom.
Ruling: "defense" from the request is not a GD stat (Doggo has no armour) — the 4th chip shows anti-air toys instead — cost if wrong: the user wanted another stat.
Ruling: ad band = 7% of the height (110–160 units) in both phases; on 1080×1920 the bag cell drops 191 → 154 — cost: a smaller bag than the demo.
Ruling: REROLL word hidden when its button is too narrow (short screens) — icon + cost remain.
Ruling: tests written before code, but the first run failed to compile, so the layout/stats/shop tests were not seen RED individually.
Final: review opus — 0 Critical, 4 Important, all fixed with RED→GREEN tests:
- swallowed tap after a long press released off the card — LongPressReleasedOffTheCard_NextTapStillBuys
- touch-down flashed the info (PointerEnter on touch) — TouchDown_DoesNotFlashTheInfo_MouseHoverDoes
- Kibble damage counted one pellet — KibbleBag_CountsEveryPellet
- Play again over the stats row in View bag — ViewBag_PlayAgainClearsTheStatsRow (first version tested a wave win, fixed to force Defeat)
Final: minor (deferred): hover during a sell-drag opens card info; hovering a card hides a bag item's detail.
Final: minor (deferred): a mouse hold ≥0.4 s cancels the purchase on desktop; any mouse button starts the hold.
Final: minor (deferred): after a mouse tap-buy the info stays hidden while the cursor is still on the card.
Final: minor (deferred): TutorialOverlay runs Linq Any() every Prepare frame; a buy during step 1 also completes step 2.
Final: minor (deferred): stats values can overflow into the next icon at very small cells.
Final: minor (deferred): throws/s sums 1/cooldown, ignoring batching (slight overstatement).
Suites: EditMode 411/411, PlayMode 159/159, player GC gate 4/4 twice; one earlier gate run failed (31/150 frames, bag 0) while the user's own build was open — not reproduced; suspected focus loss → auto-pause modal mid-measure (unproven).
