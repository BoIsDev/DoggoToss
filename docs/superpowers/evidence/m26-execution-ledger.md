# M26 ledger — user playtest of the step-4 screens (7 items)
1 Home tagline sat off the logo's ribbon, overlapping it → removed (user: "bỏ luôn cũng được").
2 LEVEL ribbon glued to PLAY → 18 px below it.
3 Shiba cut on its right (M22's crop to drop a stray sparkle) → full box again; process_flow.largest_only() keeps the dog and drops the sparkle.
4 Level coins off the dirt path → spots measured on the art (dirt centre at each height) and spaced so stars never touch the next coin; coins a bit smaller.
5 Home outer wooden frame → removed.
6 Collection selection hid under neighbouring cards → a thick gold rounded frame (select-frame.png, drawn here, 9-sliced) on top of the selected card.
7 HP bar became a blob at low HP → fill and chip are clipping windows (RectMask2D) over full-length 9-sliced art: smooth drain, intact ends.
Tests (HomeTests playtest check, HpBarTests, CollectionTests frame on top) written before the code but not run red on their own — ledgered.
Suites: EditMode 436/436, PlayMode see merge commit; galleries + shop bot 8/8. Scenes: docs/superpowers/evidence/m26/after-playtest.png.
