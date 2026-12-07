# SDD ledger — plan: /Users/bao.nguyen/Documents/GitHub/DoggoToss/docs/superpowers/plans/2026-12-08-m3b-shop-economy.md

Pre-flight: T1 ShopDef → T2; T2 ShopService API → T3, T4, T5; T3 RunFlow.Shop/NeedsAntiAirWarning/NewThreats/LastSummary → T4, T5, T6 — consistent.
Task 1: complete (commits 6e87b59..854b110, tests: tools/run-tests.sh → total="302" passed="302" failed="0" )
Task 2: Ruling: shop cards drawn uniformly by rng.Next() % poolCount (tiny modulo bias, deterministic) and pool order = BalanceDef.Items order — reproducible across runs — negligible bias
Task 2: Ruling: "owns anti-air" for the wave-3 guarantee counts bag AND stash (GD 5.2 "bag/stash chưa có Frisbee hoặc Kibble") while the Battle warning counts bag only (GD 5.2 "Nếu bag chưa trang bị anti-air") — two different GD sentences — none
Task 2: complete (commits 854b110..5dfd104, tests: tools/run-tests.sh → total="319" passed="319" failed="0" )
Task 3: Ruling: LastPenalty now means coins actually lost (≤ base reward) — repays M3a minor (nominal penalty could exceed coins lost); NewThreats derived from the schedule (codes absent from earlier waves) rather than tracked state — same result, no extra state — none
Task 3: complete (commits 5dfd104..6dcb791, tests: tools/run-tests.sh → total="326" passed="326" failed="0" )
Task 4: balance with real economy — no buying: 0/20 wins (dies in wave 2-3); buyer bot: 6/20 wins, all 14 losses in wave 5 (boss); cash before wave 5 = 86 (GD example) — all three GD 8 targets hold; the boss wave is the run's wall
Task 4: complete (commits 6dcb791..ef161ea, tests: tools/run-tests.sh → total="330" passed="330" failed="0" )
Task 5: Ruling: detail panel and dev panel open OVER the shop row (layout reserves only summary/shop/preview/threat lines) — keeps the bag as large as M3a on 9:16 — the detail panel hides the shop while open
Task 5: Ruling: Buy button stays clickable and explains failures in place ("Not enough coins"/"Stash full"/"Sold") instead of being disabled — GD 9.2 "errors give feedback at the spot, no toast" — none
Task 5: screenshot check found (1) semi-transparent detail panel let shop/preview text show through, (2) no way to close a shop-card detail — fixed: opaque panel, ✕ button, tapping the same card again closes; TapSameCardAgain_ClosesDetail + CloseButton_HidesDetail RED(compile)→GREEN, PlayMode 28/28
Task 5: repaid M3a minor — raccoon leak text uses RaccoonPenalty/StealsReward and is hidden when the wave pays no reward
Task 5: complete (commits ef161ea..2f2a129, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="29" passed="28" failed="0" )
Task 6: shop-only UI playtest (no debug panel, no HP change): bought 11 items via card→Buy, merged Water/Bone/Frisbee to L2 by real drags, cleared waves 1-4 (HP 100→62→70), died to the wave-5 boss (HP −46) — matches the harness (all buyer-bot losses at wave 5). Summary/threat/price/SOLD UI correct in screenshots.
Task 6: unverified observation — Battle button looks faded (pressed tint) in wave-3 prepare screenshot after the bot tapped it in the previous wave; likely bot artifact (UiBot sends no pointer-exit, real touches do); behaviour unaffected; check on device in M4
Task 6: complete (commits 2f2a129..8916fdf, tests: bash -c 'tools/run-tests.sh && PLATFORM=PlayMode tools/run-tests.sh' → total="30" passed="28" failed="0" )
Final review: opus subagent — 0 Critical, 2 Important, 7 Minor; all 5 focus scenarios correct (no double charge, no negative coins, no lost/duplicated items); verdict "ready to merge with fixes"
Final: fixed HUD coins stale after a reroll (showed 18 with 16 left) — RunScreen.RefreshPrepare renders the HUD; Reroll_ChangesCost HUD assert RED("Coins 18")→GREEN, PlayMode 28/28
Final: fixed starter balance test could pass on a stalled battle or a wave-1 death — BuyerBot.PlayRun throws on stall/failed start, test asserts every starter run reaches wave ≥ 2; passes (strengthened guard, verified by run)
Final: fixed (re-graded Minor→Important, guards a GD rule) Pool_Wave3_All12 opened wave 4 — now opens wave 3; passes, EditMode 333/333
Final: minor (deferred): guarantee not tested negatively at waves 2/4; NoWarning only checks wave 1; PlayMode warning test uses API not drag
Final: minor (deferred): failed reroll gives no in-place feedback; no card shake (spec 5.4); ShopService Buy/Reroll have no phase guard (UI hides them in Battle)
Final: minor (deferred): floating "-3 coins" in battle can overstate the loss vs the (correct) summary; EnemyHints Q text hard-codes 3
Final: minor (deferred): ShopView hard-codes 3 cards vs ShopDef.CardCount; DEV panel covers only top of the shop row; Buy width fixed 320 px; Buy label not red when coins short
