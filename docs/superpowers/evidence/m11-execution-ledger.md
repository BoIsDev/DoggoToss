# M11 ledger — group A (user feedback on the Mac build, 2026-12-09)
1 shop text: chip prices never wrap ("10" broke into "1/0"); names of toys without art sit in a band above the icon.
2 stats row 80 (was 60).
3 item detail as tall as its text (ItemDetailPanel.Fit), docked on the stats row.
4 wave-1 slimes in colour (user: only wave 1's slimes); silhouettes / NEW from wave 2.
5 wave preview opens big when Prepare starts, 2.5 s, then folds about its top-left into a "WAVE n" corner badge (NEW tag when the wave brings new kinds); tap badge = reopen, tap preview = close; Reduce Motion = instant.
Ruling: 2.5 s and the top-left badge under the HUD were my picks (user did not specify) — cost: a different timing/corner wanted.
Ruling: strip = summary + badge row (76) + threat line; DetailMinHeight back to 240 — the bag grows again.
Ruling: group A tests written before the code but run together (not seen RED one by one).
Final: review opus — 0 Critical, 2 Important:
- fixed: tutorial bubble covered the big preview on first run (and I had deleted the guarding test) — FirstRunTutorial_DoesNotHideTheBigPreview RED→GREEN (preview drawn over the tutorial while big).
- fixed: price test now checks the number fits its chip (passed — the fix holds); StatsRow test stays a constant check; the shop-name check is a no-op on the wave-1 shop (all kit toys) — noted.
- fixed minor: shop icon placed after the name font size.
Final: minor (deferred): chip bestfit ignores width under Overflow (no spill seen; long numbers could overlap the coin); long names can spill into a neighbour card; Buy/error rows laid out against the shrunk detail (dead today); tapping the plaque above the frame does not close the preview; badge can cover the detail ✕ on short screens (a tap closes it).
Suites: EditMode 412/412, PlayMode 175/175, player GC gate 4/4.
