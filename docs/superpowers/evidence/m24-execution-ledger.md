# M24 ledger — enemy collection (step 4, Flow mockup)
Done: CollectionScreen from Home's COLLECTION button — wooden board, "n/12 FOUND" bar, 3-column grid of the 12 kinds (summoned children
excluded): met (GameSettings.HasSeen, M18) = cream card, picture, name; unknown = dark card, silhouette, "???". Tapping a card fills
the bottom panel: picture, what it does (EnemyHints), HP / SPEED / ARMOR / DAMAGE from EnemyDef; unknown → "Not met yet…", no stats.
Tests first (CollectionTests, RED: compile, then a null Button.image on cards built while the screen is inactive — fixed by using the
card's Image directly). Self-review of screenshots: the mirrored detail picture flew off to the left (now mirrors inside a holder);
4 columns made names tiny (3 columns as in the mockup).
Opus review (no critical) — fixed: last row over the board's rim (cards now inside the cream inset, BoardInnerRect test); detail
picture over the frame (inner frame + test); stats in the device culture ("x0,45" on Vietnamese phones → invariant, tested under vi-VN);
no selected-card mark (gold outline, tested); names on the rim (raised + cream outline); negative sizes on tiny windows (clamped);
spec said 11 kinds (12); Collection hidden when a new run binds.
Final: minor (deferred): names can shrink to 10 px on very small windows; the default selection is the first met kind.
Suites: EditMode 436/436, PlayMode see merge; galleries 3/3. Scenes: docs/superpowers/evidence/m24/{1080x1920,1536x2048,1080x2400}.
